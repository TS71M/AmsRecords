using System.Globalization;
using System.Text.RegularExpressions;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Assistant;

public static class AssistantProductSourceRateCommand
{
    public const string Lead = @"^(?:please\s+|bitte\s+)?(?:use\s+(?:the\s+)?(?:source|printed)\s+rate|verwende\s+(?:die\s+)?(?:quellaufwandmenge|gedruckte\s+aufwandmenge))";
    public const string FollowUpPrefix = @"^(?:for that source rate|für diese quellaufwandmenge)[\s,:–—-]+";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Instruction = new(Lead
        + @"(?:\s+(?<target>(?:(?:for|für|number|nummer)\s+)[^;!?\r\n]{1,150}?))?\s+(?:as\s+(?:the\s+)?|als\s+)"
        + @"(?:(?<recommended>recommended(?:\s+rate)?|empfohlene\s+aufwandmenge)|(?:application\s+)?rate|aufwandmenge)[.!]?\z", Options);
    static readonly Regex FollowUp = new(FollowUpPrefix, Options);
    static readonly Regex ChoicePrefix = new(@"\A(?:option nummer|option|number|nummer)\s+", Options);
    static readonly Regex LabelPrefix = new(@"\A(?:for|für)\s+", Options);

    public static bool IsFollowUp(string question) => FollowUp.IsMatch(question.Trim());

    public static (string Target, bool AsRecommended)? Read(string question, bool? pendingRecommended = null, bool allowBareReply = false)
    {
        question = question.Trim();
        if (question.Length is 0 or > 360 || question.IndexOfAny(['?', '\r', '\n', ';']) >= 0) return null;
        var command = Instruction.Match(question);
        if (command.Success)
            return (command.Groups["target"].Value.Trim().TrimEnd('.', '!'), command.Groups["recommended"].Success);
        var followUp = FollowUp.Match(question);
        return pendingRecommended.HasValue && (followUp.Success || allowBareReply)
            ? (question[followUp.Length..].Trim().TrimEnd('.', '!'), pendingRecommended.Value) : null;
    }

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
