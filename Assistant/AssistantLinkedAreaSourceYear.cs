using System.Globalization;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantLinkedAreaSourceYear
{
    public const string Pattern = @"^\s*(?:(?:use|from|year|aus|jahr)\s+)?(?<year>(?:19|20)[0-9]{2}|2100)[.!]?\s*$";

    public static int? Read(string answer)
    {
        var match = Regex.Match(answer, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : null;
    }
}
