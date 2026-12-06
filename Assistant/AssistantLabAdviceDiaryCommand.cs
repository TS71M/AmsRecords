using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantLabAdviceDiaryCommand
{
    public const string Pattern = @"^\s*(?:(?:please\s+)?(?:add|copy|record|save)\s+(?:the|those|these)\s+(?:(?<earlier>earlier|previous)\s+)?lab(?:oratory)?\s+recommendations\s+(?:(?:to|in)\s+(?:the|my|today['’]s)\s+(?:field\s+)?diary|as\s+a\s+diary\s+note)"
        + @"|(?:bitte\s+)?(?:übernimm|kopiere|speichere)\s+(?:die|diese)\s+(?:(?<earlierGerman>früheren|vorherigen)\s+)?laborempfehlungen\s+(?:ins|im)\s+tagebuch)\s*[.!]?\s*$";

    public static bool? ReadEarlier(string question)
    {
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["earlier"].Success || match.Groups["earlierGerman"].Success : null;
    }
}
