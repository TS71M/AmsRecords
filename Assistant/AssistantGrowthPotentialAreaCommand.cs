using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantGrowthPotentialAreaCommand
{
    public const string Pattern = @"^(?:please\s+|bitte\s+)?(?:(?:use|verwende|nutze)\s+([^\r\n]{1,250}?)\s+(?:as\s+the\s+growth\s+potential\s+area|als\s+wachstumspotenzial-?bereich)|(?:set|change)\s+the\s+growth\s+potential\s+area\s+to\s+([^\r\n]{1,250}?)|setze\s+den\s+wachstumspotenzial-?bereich\s+auf\s+([^\r\n]{1,250}?))[.!]?$";

    public static string? ReadArea(string question)
    {
        var match = Regex.Match(question.Trim(), Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var name = match.Groups.Cast<Group>().Skip(1).Single(group => group.Success).Value
            .Trim().Trim('"', '\'', '“', '”', '„').Trim();
        return name.Length == 0 ? null : name;
    }
}
