using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantPlanningEvidenceCommand
{
    public const string Pattern =
        @"^\s*(?:(?:please\s+)?compare\s+(?:the\s+)?(?:captured|frozen)\s+planning evidence\s+for\s+this\s+draft\s+(?:with|against)\s+(?:the\s+)?current\s+sources"
        + @"|what changed in this draft['\u2019]s (?:captured|frozen) planning evidence since capture"
        + @"|how does this draft['\u2019]s (?:captured|frozen) planning evidence compare with (?:the )?current sources"
        + @"|vergleiche\s+(?:bitte\s+)?die\s+(?:erfassten|eingefrorenen)\s+planungsgrundlagen\s+dieses\s+entwurfs\s+mit\s+den\s+aktuellen\s+quellen)\s*[.!?]?\s*$";

    public static bool Matches(string question)
        => question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
