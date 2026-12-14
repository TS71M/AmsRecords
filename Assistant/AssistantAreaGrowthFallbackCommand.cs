using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantAreaGrowthFallbackCommand
{
    const string Unit = @"°\s*[CF]|[CF]|(?:degrees?\s+|grad\s+)?(?:celsius|fahrenheit)";
    public const string Pattern = @"^(?:please\s+|bitte\s+)?(?:set\s+(?:the\s+)?growth\s+potential\s+fallback(?:\s+for\s+(?<area>[^\r\n]{1,160}?))?\s+to|setze\s+(?:die\s+)?ersatztemperatur\s+für\s+(?:das\s+)?wachstumspotenzial(?:\s+in\s+(?<germanArea>[^\r\n]{1,160}?))?\s+auf)\s+(?<amount>[+-]?\d{1,4}(?:[.,]\d{1,4})?)(?:\s*(?<unit>" + Unit + @"))?\s*[.!]?$";
    public const string UnitReplyPattern = @"^(?:(?<explicit>fallback\s+unit|einheit\s+der\s+ersatztemperatur)\s*:\s*)?(?<unit>" + Unit + @")\s*[.!]?$";
    public const string UnitPrompt = "Is that fallback temperature in °C or °F?";

    public static Match? Read(string question)
        => ReadMatch(question, Pattern);

    public static Match? ReadUnitReply(string question)
        => ReadMatch(question, UnitReplyPattern);

    static Match? ReadMatch(string question, string pattern)
    {
        if (question.Length > 300) return null;
        var match = Regex.Match(question.Trim(), pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match : null;
    }

    public static bool MatchesArea(Match command, string area)
    {
        var name = (command.Groups["area"].Success ? command.Groups["area"] : command.Groups["germanArea"]).Value;
        return name.Length == 0 || name.Trim().Trim('"', '\'', '“', '”', '„').Trim().Equals(area, StringComparison.OrdinalIgnoreCase);
    }
}
