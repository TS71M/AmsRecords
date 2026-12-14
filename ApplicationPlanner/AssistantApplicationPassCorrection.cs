using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using AmsRecords.Assistant;
using Lib.Enums;
using Lib.Utilities;
using AgronomyUnits = Lib.Enums.Units;

namespace AmsRecords.ApplicationPlanner;

public sealed record AssistantApplicationPassCorrection(
    DateOnly? Date = null, decimal? AreaM2 = null, decimal? CarrierLitres = null, string? Reason = null)
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const string Cardinal = AssistantSpokenNumbers.CardinalPhrasePattern;
    const string Digit = "(?:" + AssistantSpokenNumbers.DigitPattern + ")";
    const string Amount = @"(?:" + Cardinal + @"|[0-9]+)\s+(?:point|komma)\s+" + Digit + @"(?:\s+" + Digit + "){0,5}"
        + @"|[0-9]+(?:[.,][0-9]+)?|" + Cardinal;
    public const string CommandLead = @"^\s*(?:(?:can|could|would)\s+you\s+)?(?:(?:please|bitte)\s+)?(?:"
        + @"(?:set|change|correct)\s+(?:the\s+)?(?:(?<date>application date)|(?<area>(?:actual\s+)?treated area)|(?<carrier>(?:actual\s+)?carrier volume))\s+to\s+"
        + @"|(?:setze|ändere|korrigiere)\s+(?:bitte\s+)?(?:das\s+|die\s+)?(?:(?<date>anwendungsdatum)|(?<area>behandelte fläche)|(?<carrier>trägermenge))\s+auf\s+)";
    static readonly Regex Command = new(CommandLead
        + @"(?<reading>[^\r\n;!?]+?)(?:\s+(?:because|weil)\s+(?<reason>[^\r\n]+))?\s*[.!?]?\s*$", Options);
    static readonly Regex Quantity = new(@"^(?<number>" + Amount + @")\s*(?<unit>\p{L}[\p{L}\p{N}\s²³.^-]{0,60})$", Options);
    static readonly Regex NumberOnly = new("^(?:" + Amount + ")$", Options);
    public const string UnitReplyPrefix = @"^(?:unit|einheit|unidad|unité|unidade)(?:\s*[:,]\s*|\s+)";
    static readonly Regex UnitReplyLead = new(UnitReplyPrefix, Options);
    static readonly Regex UnitQualifier = new(@"^(?:US|UK|Imperial)$", Options);
    public const string ReasonReplyPrefix =
        @"^\s*(?:(?:please|bitte)\s+)?(?:(?:correction reason|korrekturgrund|motivo de la corrección|motif de la correction|motivo da correção)(?:\s*[:,]\s*|\s+)"
        + @"|(?:set|change)\s+(?:the\s+)?correction reason\s+to\s+|(?:setze|ändere)\s+(?:den\s+)?korrekturgrund\s+auf\s+)";
    static readonly Regex ReasonLead = new(ReasonReplyPrefix, Options);

    public const string AreaUnitPrompt = "Which area unit did you mean? Reply with “Unit: hectares” or the unit you used.";
    public const string CarrierUnitPrompt = "Which volume unit did you mean? Reply with “Unit: litres” or the unit you used. For gallons, specify US or Imperial.";
    public const string ReasonPrompt = "What is the reason for this application correction? Reply with “Correction reason:” followed by the reason.";

    public static bool IsInstruction(string text) => text.Length <= 1200 && (Command.IsMatch(text) || ReasonLead.IsMatch(text));

    public sealed record MissingQuantityUnit(bool IsArea, decimal Amount, string? Reason, string? UnqualifiedUnit = null)
    {
        public AssistantApplicationPassCorrection? WithUnit(string unitName)
        {
            if (UnqualifiedUnit is not null && UnitQualifier.IsMatch(unitName)) unitName += " " + UnqualifiedUnit;
            var unit = IsArea ? AgronomyUnitCatalog.Find(unitName, UnitTypes.Surface) : AgronomyUnitCatalog.FindExplicitVolume(unitName);
            var precision = IsArea ? RecordFieldApplicationDto.AreaDecimals : RecordFieldApplicationDto.VolumeDecimals;
            if (unit is null || !AgronomyUnitCatalog.TryConvertAtPrecision(Amount, unit.Id,
                    IsArea ? AgronomyUnits.m2 : AgronomyUnits.l, precision, out var converted)
                || converted is not { } value || decimal.Round(value, precision) != value) return null;
            if (IsArea)
                return value > 0 && value < 100000000000m ? new(AreaM2: value, Reason: Reason) : null;
            return value >= 0 && value < 1000000000m ? new(CarrierLitres: value, Reason: Reason) : null;
        }
    }

    public static AssistantApplicationPassCorrection? Read(string text, string? culture) => Read(text, culture, out _);

    public static AssistantApplicationPassCorrection? Read(string text, string? culture, out MissingQuantityUnit? missingUnit)
    {
        missingUnit = null;
        if (text.Length > 1200 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (ReadReasonReply(text) is { } directReason) return new(Reason: directReason);
        var match = Command.Match(text);
        if (!match.Success) return null;
        var reading = match.Groups["reading"].Value.Trim().TrimEnd('.');
        var reason = CleanReason(match.Groups["reason"].Value);
        if (match.Groups["reason"].Success && reason is null) return null;
        if (match.Groups["date"].Success)
            return AssistantCalendarDates.ReadExactDate(reading, culture) is { Year: >= 1900 and <= 2100 } date
                ? new(Date: date, Reason: reason) : null;
        var area = match.Groups["area"].Success;
        var bareAmount = NumberOnly.IsMatch(reading);
        var quantity = Quantity.Match(reading);
        if (!bareAmount && !quantity.Success) return null;
        var literal = bareAmount ? reading : quantity.Groups["number"].Value;
        var normalized = AssistantSpokenNumbers.NormalizeDecimals(literal).Replace(',', '.');
        decimal? amount = decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var numeric)
            ? numeric : AssistantSpokenNumbers.ReadCardinalPhrase(literal);
        if (amount is not { } readingAmount || area && readingAmount <= 0) return null;
        var pending = new MissingQuantityUnit(area, readingAmount, reason);
        if (bareAmount) { missingUnit = pending; return null; }
        var unitName = quantity.Groups["unit"].Value.Trim();
        if (!area && (AgronomyUnitCatalog.IsUnqualifiedLiquidUnit(unitName) || AgronomyUnitCatalog.IsUnqualifiedDryCapacityUnit(unitName)))
            missingUnit = pending with { UnqualifiedUnit = unitName };
        return pending.WithUnit(unitName);
    }

    public static string? ReadUnitReply(string text)
    {
        if (text.Length > 80 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        var reading = text.Trim().TrimEnd('.', '!', '?').TrimEnd();
        var prefix = UnitReplyLead.Match(reading);
        if (prefix.Success) return reading[prefix.Length..];
        if (reading.StartsWith("in ", StringComparison.OrdinalIgnoreCase)) reading = reading[3..].TrimStart();
        return AgronomyUnitCatalog.Find(reading, UnitTypes.Surface) is not null
            || AgronomyUnitCatalog.FindExplicitVolume(reading) is not null
            || AgronomyUnitCatalog.IsUnqualifiedLiquidUnit(reading) || AgronomyUnitCatalog.IsUnqualifiedDryCapacityUnit(reading)
            || UnitQualifier.IsMatch(reading) ? reading : null;
    }

    public static string? ReadReasonReply(string text)
    {
        if (text.Length > 1200 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        var lead = ReasonLead.Match(text);
        return lead.Success ? CleanReason(text[lead.Length..]) : null;
    }

    static string? CleanReason(string text)
    {
        var value = text.Trim().Trim('"', '“', '”', '„').Trim();
        return value.Length is > 0 and <= 1000 ? value : null;
    }
}
