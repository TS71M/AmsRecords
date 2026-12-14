using System.Globalization;
using System.Text.RegularExpressions;
using Lib.Planning;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Assistant;

public static class AssistantProductSourceRateCommand
{
    const string EnglishBound = @"(?:(?<lower>lower|minimum)|(?<upper>upper|maximum))(?:\s+end)?";
    const string GermanBound = @"(?:(?<germanLower>untergrenze)|(?<germanUpper>obergrenze))";
    public const string Lead = @"^(?:please\s+|bitte\s+)?(?:use\s+(?:the\s+)?(?:" + EnglishBound
        + @"\s+of\s+(?:the\s+)?)?(?:source|printed)\s+rate|verwende\s+(?:die\s+)?(?:" + GermanBound
        + @"\s+der\s+)?(?:quellaufwandmenge|gedruckte[n]?\s+aufwandmenge))";
    public const string FollowUpPrefix = @"^(?:for that source rate|für diese quellaufwandmenge)[\s,:–—-]+";
    public const string BoundReply = @"^(?:(?:the\s+)?" + EnglishBound + @"|(?:die\s+)?" + GermanBound + @")[.!]?$";
    public const string ChooseBound = "Which end of the printed range should I use? Reply with “lower end” or “upper end”.";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Instruction = new(Lead
        + @"(?:\s+(?<target>(?:(?:for|für|number|nummer)\s+)[^;!?\r\n]{1,150}?))?\s+(?:as\s+(?:the\s+)?|als\s+)"
        + @"(?:(?<recommended>recommended(?:\s+rate)?|empfohlene\s+aufwandmenge)|(?:application\s+)?rate|aufwandmenge)[.!]?\z", Options);
    static readonly Regex FollowUp = new(FollowUpPrefix, Options);
    static readonly Regex BoundOnly = new(BoundReply, Options);
    static readonly Regex ChoicePrefix = new(@"\A(?:option nummer|option|number|nummer)\s+", Options);
    static readonly Regex LabelPrefix = new(@"\A(?:for|für)\s+", Options);

    public static bool IsFollowUp(string question) => FollowUp.IsMatch(question.Trim());

    public enum RateBound { Lower, Upper }

    public readonly record struct Selection(string Target, bool AsRecommended, RateBound? Bound);

    public static Selection? Read(string question, Selection? pending = null, bool allowBareReply = false)
    {
        question = question.Trim();
        if (question.Length is 0 or > 360 || question.IndexOfAny(['?', '\r', '\n', ';']) >= 0) return null;
        var command = Instruction.Match(question);
        if (command.Success)
            return new(command.Groups["target"].Value.Trim().TrimEnd('.', '!'), command.Groups["recommended"].Success, ReadBound(command));
        var followUp = FollowUp.Match(question);
        if (pending is not { } previous || (!followUp.Success && !allowBareReply)) return null;
        var choice = question[followUp.Length..].Trim().TrimEnd('.', '!');
        if (choice.Length == 0) return null;
        var bound = BoundOnly.Match(choice);
        return bound.Success ? previous with { Bound = ReadBound(bound) } : previous with { Target = choice };

        static RateBound? ReadBound(Match match) => match.Groups["lower"].Success || match.Groups["germanLower"].Success ? RateBound.Lower
            : match.Groups["upper"].Success || match.Groups["germanUpper"].Success ? RateBound.Upper : null;
    }

    public static ProductSourceRateDto? ResolveRate(ProductSourceRateDto rate, RateBound? bound)
    {
        if (bound is null) return rate.ExactAmount.HasValue ? rate : null;
        if (bound is not (RateBound.Lower or RateBound.Upper)
            || rate.ConvertedAmount.HasValue || rate.ConvertedUnit is not null
            || ReadPrintedBound(rate, upper: false) is not { } lower
            || ReadPrintedBound(rate, upper: true) is not { } upper || lower >= upper)
            return null;

        var amount = bound == RateBound.Upper ? upper : lower;
        var exact = rate with { Minimum = amount, Maximum = amount, PrintedMinimum = null, PrintedMaximum = null };
        return exact.ExactAmount.HasValue ? exact : null;
    }

    static decimal? ReadPrintedBound(ProductSourceRateDto rate, bool upper)
    {
        if (rate.PrintedMinimum is null && rate.PrintedMaximum is null)
            return (upper ? rate.Maximum : rate.Minimum) is > 0 and var amount ? amount : null;
        return ProductCatalogueRate.TryReadPrintedAmount(upper ? rate.PrintedMaximum : rate.PrintedMinimum,
            out var printed, out var fraction) && fraction is not { HasTerminatingDecimal: false } ? printed : null;
    }

    public static bool CanChooseBound(ProductSourceRateDto rate)
        => ResolveRate(rate, RateBound.Lower) is not null || ResolveRate(rate, RateBound.Upper) is not null;

    public static ProductSourceRateDto[] Select(string target, IReadOnlyList<ProductSourceRateDto> rates)
    {
        var choice = ChoicePrefix.Replace(target, "");
        var number = AssistantProductCreationCommand.ReadSpokenPackAmount(choice)
            ?? (int.TryParse(choice, NumberStyles.None, CultureInfo.InvariantCulture, out var typed) ? typed : (decimal?)null);
        if (number is { } position && position == decimal.Truncate(position) && position >= 1 && position <= rates.Count)
            return [rates[(int)position - 1]];
        var label = LabelPrefix.Replace(target, "").Trim('"', '“', '”', '„', '‘', '’', '\'').Trim();
        return rates.Where(item => target.Length == 0 || string.Equals(item.SiteOrTarget?.Trim(), label, StringComparison.OrdinalIgnoreCase))
            .Take(2).ToArray();
    }

    public static string Describe(IReadOnlyList<ProductSourceRateDto> rates, CultureInfo culture)
        => string.Join(" · ", rates.Take(12).Select((item, index) =>
            $"{index + 1}. {item.SiteOrTarget} {item.DisplayPrintedRate(culture)} {item.Unit}"));
}
