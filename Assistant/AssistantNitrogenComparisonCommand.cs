using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantNitrogenComparisonCommand
{
    public const string ReferencePattern = @"^\s*(?:(?:for|in)\s+(?:that|the\s+(?:earlier|previous))\s+(?:fertili[sz]er|nitrogen) comparison"
        + @"|für (?:diesen|den früheren|den vorherigen) (?:dünge|stickstoff)vergleich)(?:\s*[,:]\s*|\s+)(?<answer>[^\r\n]+)$";
    public const string MonthlyPattern = @"^\s*(?:please\s+|bitte\s+)?(?:(?:(?:can|could|would) you\s+)?(?:please\s+)?"
        + @"(?:(?:show|compare)\s+(?:me\s+)?(?:it|that|(?:the\s+)?(?:comparison|(?:nitrogen\s+)?differences?))\s+|break\s+(?:it|that)\s+down\s+))?"
        + @"(?:month by month|by month|per month|monthly|monatlich|nach monaten)\s*[.!?]?\s*$";
    public const string BasisPattern = @"^\s*(?:(?:now|and|what about|jetzt|und)\s+)?"
        + @"(?:(?:(?:can|could|would) you\s+)?(?:please\s+)?(?:show|compare)\s+(?:me\s+)?)?(?:the\s+|den\s+)?"
        + @"(?:actually\s+applied|applied|actual|scheduled|intended|tatsächlich\s+ausgebracht\w*|ausgebracht\w*|terminiert\w*|beabsichtigt\w*)(?:\s+(?:nitrogen|stickstoff|N))?(?:\s+(?:instead|only|bitte))?\s*[.!?]?\s*$";

    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static bool IsFollowUp(string question, bool hasRecentComparison)
    {
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n']) >= 0) return false;
        var reference = Regex.Match(question, ReferencePattern, Options);
        var answer = reference.Success ? reference.Groups["answer"].Value : question;
        return (reference.Success || hasRecentComparison)
            && (Regex.IsMatch(answer, MonthlyPattern, Options) || Regex.IsMatch(answer, BasisPattern, Options));
    }
}
