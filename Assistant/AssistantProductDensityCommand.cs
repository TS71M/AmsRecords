using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Planning;
using Lib.Utilities;
using DensityUnits = Lib.Enums.Units;
using UnitTypes = Lib.Enums.UnitTypes;

namespace AmsRecords.Assistant;

public static class AssistantProductDensityCommand
{
    public const string BrowserPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:(?:set|change|correct|setze|ändere|korrigiere)\s+(?:(?:the|die)\s+)?(?:product\s+)?(?:density|dichte)\s+(?:to|auf)\s+|(?:density|dichte)\s*[:=]\s*)";
    public const string UnitReplyPattern = @"^\s*(?:density unit|dichteeinheit|einheit der dichte)\s*[:=]\s*";
    public const string MeasurementRequired = "Give one positive density with its unit, for example 1.24 kg/L.";
    public const string UnitRequired = "Which density unit should I use for that value? For example, kg/L, kg/m³ or g/mL.";
    public const string Prepared = "Review the prepared product density before saving.";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Command = new(BrowserPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex UnitReply = new(UnitReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    public static readonly Regex Amount = new(
        @"\A(?<amount>[+-]?\d+(?:[.,]\d+)?|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")\s*(?<unit>\p{L}[^\r\n]{0,79})\z",
        Options, TimeSpan.FromMilliseconds(100));

    public readonly record struct Edit(bool Recognized, decimal? DensityKgPerL, bool AwaitingUnit = false, bool Resumed = false);

    public static IReadOnlyList<string> UnitChoices { get; } = AgronomyUnitCatalog.All
        .Where(unit => unit.Type == UnitTypes.Density)
        .SelectMany(unit => unit.Aliases.Append(unit.Symbol).Append(unit.DisplaySymbol).Append(unit.Name))
        .Where(unit => FindUnit(unit) is not null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static Edit Read(string question, CultureInfo culture, string? pendingQuestion = null)
    {
        if (!ValidText(question)) return default;
        if (Command.Match(question) is { Success: true } command)
        {
            var literal = TrimReply(question[command.Length..]);
            return new(true, ReadQuantity(literal, culture), AwaitingUnit: ReadPositiveAmount(literal, culture) is not null);
        }
        if (pendingQuestion is null || !ValidText(pendingQuestion)
            || Command.Match(pendingQuestion) is not { Success: true } original
            || ReadPositiveAmount(TrimReply(pendingQuestion[original.Length..]), culture) is not { } amount) return default;

        var prefix = UnitReply.Match(question);
        var unit = FindUnit(TrimReply(question[prefix.Length..]));
        if (unit is null && !prefix.Success) return default;
        var density = unit is null ? null : ConvertDensity(amount, unit.Id);
        return new(true, density, AwaitingUnit: density is null, Resumed: true);
    }

    public static decimal? ReadQuantity(string literal, CultureInfo culture)
    {
        var normalized = AssistantSpokenNumbers.NormalizeDecimals(literal);
        return Amount.Match(normalized) is { Success: true } match
            && FindUnit(match.Groups["unit"].Value) is { } unit
            && ReadPositiveAmount(match.Groups["amount"].Value, culture, normalized != literal) is { } amount
            ? ConvertDensity(amount, unit.Id) : null;
    }

    static bool ValidText(string text) => text.Length is > 0 and <= 180 && text.IndexOfAny(['?', ';', '\r', '\n']) < 0;
    static string TrimReply(string text) => text.Trim().TrimEnd('.', '!').TrimEnd();
    static AgronomyUnitDefinition? FindUnit(string text) => AgronomyUnitCatalog.IsUnqualifiedPoundsPerGallon(text)
        ? null : AgronomyUnitCatalog.FindExplicitDensity(text);

    static decimal? ReadPositiveAmount(string literal, CultureInfo culture, bool fromSpeech = false)
    {
        var number = AssistantSpokenNumbers.NormalizeDecimals(literal);
        var grouping = culture.NumberFormat.NumberGroupSeparator;
        var ambiguous = !fromSpeech && literal == number && grouping is ("." or ",") && Regex.IsMatch(number,
            @"^[+-]?[1-9]\d{0,2}" + Regex.Escape(grouping) + @"\d{3}$", RegexOptions.CultureInvariant);
        if (ambiguous) return null;
        decimal? amount = decimal.TryParse(number.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) ? value : AssistantSpokenNumbers.ReadCardinalPhrase(number);
        return amount is > 0 ? amount : null;
    }

    static decimal? ConvertDensity(decimal amount, DensityUnits unit)
        => AgronomyUnitCatalog.TryConvertAtPrecision(amount, unit, DensityUnits.density_kg_l,
            ApplicationPlanProductGuidance.DensityDecimalPlaces, out var canonical) && canonical is > 0 ? canonical : null;
}
