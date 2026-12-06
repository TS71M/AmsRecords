using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.ApplicationPlanner;

public sealed record AssistantAnnualNutrientTargetCommand(string Nutrient, decimal Amount, string? Unit, string? Zone)
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const string Name = @"[^\r\n;!?]{1,80}?";
    const string Cardinal = AssistantSpokenNumbers.CardinalPhrasePattern;
    const string Digit = "(?:" + AssistantSpokenNumbers.DigitPattern + ")";
    const string SpokenDecimal = @"(?:[0-9]+|" + Cardinal + @")\s+(?:point|komma)\s+" + Digit + @"(?:\s+" + Digit + "){0,5}";
    const string AmountPattern = SpokenDecimal + @"|[0-9]+(?:[.,][0-9]+)?|" + Cardinal;
    const string ReplySeparator = @"(?:\s*[:,]\s*|\s+)";
    public const string Pattern = @"^\s*(?:(?:can|could|would)\s+you\s+)?(?:(?:please|bitte)\s+)?(?:(?:set|change)\s+(?:the\s+)?annual\s+"
        + @"(?:(?:nutrient\s+)?target\s+for\s+(?<nutrient>" + Name + @")|(?<name>" + Name + @")\s+target)"
        + @"|(?:setze|ändere)\s+(?:bitte\s+)?(?:das\s+)?jahresziel\s+für\s+(?<german>" + Name + @"))"
        + @"(?<zoneClause>\s+in\s+(?:the\s+|der\s+)?zone\s+(?<zone>[^\r\n;!?]{1,100}?))?\s+(?:to|auf)\s+"
        + @"(?<amount>" + AmountPattern + @")(?:\s*(?<unit>\p{L}[^\r\n;!?]{0,119}?))?\s*[.!?]?\s*$";
    public const string UnitReplyPrefix = @"^\s*(?:target\s+unit|zieleinheit)" + ReplySeparator;
    public const string ZoneReplyPrefix = @"^\s*(?:target\s+zone|zielzone)" + ReplySeparator;
    public const string ZonePrompt = "Which treatment zone should use this annual target? Reply with Target zone followed by its exact name.";
    public const string UnitPrompt = "What mass-per-area unit should I use for the annual nutrient target? For example, g/m² or kg/ha.";

    public static AssistantAnnualNutrientTargetCommand? Read(string question)
    {
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, Pattern, Options);
        if (!match.Success) return null;
        var literal = match.Groups["amount"].Value;
        var normalized = AssistantSpokenNumbers.NormalizeDecimals(literal).Replace(',', '.');
        decimal? amount = decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            ? number : AssistantSpokenNumbers.ReadCardinalPhrase(literal);
        if (!amount.HasValue) return null;
        var nutrient = (match.Groups["nutrient"].Success ? match.Groups["nutrient"] :
                match.Groups["name"].Success ? match.Groups["name"] : match.Groups["german"])
            .Value.Trim().Trim('"', '“', '”', '„').Trim();
        var unit = match.Groups["unit"].Value.Trim();
        if (Regex.IsMatch(unit, @"\A(?:or|oder|to|bis|and|und|point|komma|" + Cardinal + @")(?![\p{L}\d])", Options))
            return null;
        var zone = CleanZone(match.Groups["zone"].Value);
        return nutrient.Length > 0 && (!match.Groups["zone"].Success || zone is not null)
            ? new(nutrient, amount.Value, unit.Length == 0 ? null : unit, zone) : null;
    }

    public static string? CleanZone(string value)
    {
        var zone = value.Trim().TrimEnd('.', '!', '?').Trim().Trim('"', '“', '”', '„').Trim();
        return zone.Length is > 0 and <= 100 && zone.IndexOfAny(['\r', '\n', ';']) < 0 ? zone : null;
    }

    public static string WithoutZone(string question)
    {
        var clause = Regex.Match(question, Pattern, Options).Groups["zoneClause"];
        return clause.Success ? question.Remove(clause.Index, clause.Length) : question;
    }
}
