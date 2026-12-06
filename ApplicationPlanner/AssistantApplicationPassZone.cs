using System.Text.RegularExpressions;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantApplicationPassZone
{
    const string QuotedName = """(?:"[^"\r\n]{1,150}"|“[^”\r\n]{1,150}”|„[^“”\r\n]{1,150}[“”])""";
    const string FollowedBy = @"(?=[ \t]*(?:[,.;!?]|$)|[ \t]+(?:and (?:set|change|correct)|und (?:setze|ändere|korrigiere))\b"
        + @"|[ \t]+(?:to|auf)[ \t]+[0-9])";
    internal const string Qualifier = @"\b(?:in zone|in der zone)\b";
    const string SpokenName = "(?:(?!" + Qualifier + ")" + """[^"“”„\r\n;!?]){1,150}?""";
    public const string Pattern = "(?<qualifier>" + Qualifier + @")[ \t]*(?:(?<zone>"
        + QuotedName + "|" + SpokenName + ")" + FollowedBy + ")?|" + QuotedName;

    static readonly Regex Zone = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (bool Specified, string? Name) Read(string question)
    {
        var matches = Zone.Matches(question).Where(match => match.Groups["qualifier"].Success).Take(2).ToArray();
        return matches switch
        {
            [] => (false, null),
            [var match] when match.Groups["zone"].Success => (true, match.Groups["zone"].Value.Trim().Trim('"', '“', '”', '„').Trim()),
            _ => (true, null)
        };
    }
}
