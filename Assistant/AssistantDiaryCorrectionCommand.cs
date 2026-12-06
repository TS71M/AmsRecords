using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantDiaryCorrectionCommand
{
    public const string LeadPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:(?:rename|(?<germanRename>benenne))\s+"
        + @"|(?<note>(?:change\s+(?:the\s+)?note\s+(?:of|on|for)|(?<germanNote>ändere)\s+die\s+notiz\s+(?:von|für))\s+)"
        + @"|(?<append>(?:append\s+to\s+(?:the\s+)?note\s+(?:of|on|for)|ergänze\s+die\s+notiz\s+(?:zu|von|für))\s+))"
        + @"(?:(?:the|den|dem)\s+)?(?:diary\s+entry|tagebucheintrag)\b\s*";
    public const string ReferencePattern = @"^\s*(?:for that diary correction|für diese tagebuchkorrektur)[\s,:–—-]+";
    public const string NumericDatePattern = @"(?:\d{4}-\d{1,2}-\d{1,2}|\d{1,2}\.\d{1,2}\.\d{4})";
    const string TimePattern = @"\d{1,2}:\d{2}(?:\s*[ap]\.?m\.?)?(?:\s+UTC)?";
    public const string BareDetailPattern = @"^\s*(?:(?:use|on|vom|am)\s+)?(?:" + NumericDatePattern
        + @"(?:\s+(?:at|um)\s+" + TimePattern + @")?|(?:(?:at|um)\s+)?" + TimePattern + @")\.?\s*$";

    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public static Match MatchLead(string question) => Regex.Match(question, LeadPattern, Words);
    public static Match MatchReference(string question) => Regex.Match(question, ReferencePattern, Words);
    public static bool IsBareDetail(string question) => Regex.IsMatch(question, BareDetailPattern, Words);
}
