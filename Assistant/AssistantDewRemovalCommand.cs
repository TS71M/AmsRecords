using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantDewRemovalCommand
{
    const string Clock = @"\d{1,2}(?::\d{2})?(?:[ \t]*(?:[ap]\.?m\.?|uhr(?:[ \t]+\d{2})?))?";
    const string English = @"(?:(?:we|i)\s+)?removed\s+(?:the\s+)?dew\s+today\s+from\s+(?<start>" + Clock
        + @")\s+to\s+(?<finish>" + Clock + @")(?:\s+and\s+(?:finished|covered)\s+(?<coverage>\d{1,3})\s*(?:%|percent)\s+of\s+the\s+field)?";
    const string German = @"(?:wir\s+haben\s+)?heute\s+(?:den\s+)?tau\s+von\s+(?<beginn>" + Clock
        + @")\s+bis\s+(?<ende>" + Clock + @")\s+entfernt(?:\s+und\s+(?<abdeckung>\d{1,3})\s*(?:%|prozent)\s+der\s+anlage\s+(?:bearbeitet|abgedeckt))?";
    public const string RequestPattern = @"^\s*(?:" + English + "|" + German
        + @")\s*\.?(?:\s+(?:open\s+it\s+for\s+review|bitte\s+zur\s+prüfung\s+öffnen)\.?)?\s*$";

    public const string StartQuestion = "What local time did dew removal start?";
    public const string FinishQuestion = "What local time did dew removal finish?";
    public const string CoverageQuestion = "What whole percent of the field did the dew removal cover?";
    public const string EarlierFinishQuestion = "The finish time is earlier than the start time. What local time did dew removal finish?";
    public const string StartReplyPattern = @"^\s*(?:(?:(?:we|it)\s+)?started|start|beginn)?\s*(?:(?:at|um)\s+)?(?<clock>" + Clock + @")\s*[.!]?\s*$";
    public const string FinishReplyPattern = @"^\s*(?:(?:(?:we|it)\s+)?finished|finish|ende)?\s*(?:(?:at|um)\s+)?(?<clock>" + Clock + @")\s*[.!]?\s*$";
    public const string CoverageReplyPattern = @"^\s*(?:(?:we\s+covered|coverage(?:\s+was)?|abdeckung(?:\s+war)?)\s+)?(?<value>\d{1,3})\s*(?:%|percent|prozent)?\s*[.!]?\s*$";
    public const string ReferencedReplyPattern = @"^\s*(?:for that dew removal|für diese tauentfernung)(?:\s*[,–:]\s*|\s+)(?<answer>\S[\s\S]*)$";

    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public static Match Read(string question) => Regex.Match(question, RequestPattern, Options);
    public static string? ReadReferencedReply(string question)
        => Regex.Match(question, ReferencedReplyPattern, Options) is { Success: true } match ? match.Groups["answer"].Value : null;

    public static bool IsPrompt(string prompt, Func<string, string> translate) => ReplyPattern(prompt, translate) is not null;
    public static bool IsReply(string question, string prompt, Func<string, string> translate)
        => ReplyPattern(prompt, translate) is { } pattern && Regex.IsMatch(question, pattern, Options);

    static string? ReplyPattern(string prompt, Func<string, string> translate)
        => prompt == translate(StartQuestion) ? StartReplyPattern
            : prompt == translate(FinishQuestion) || prompt == translate(EarlierFinishQuestion) ? FinishReplyPattern
            : prompt == translate(CoverageQuestion) ? CoverageReplyPattern : null;
}
