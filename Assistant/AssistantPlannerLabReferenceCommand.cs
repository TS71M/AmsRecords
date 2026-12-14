using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantPlannerLabReferenceCommand
{
    public const string Pattern = @"^\s*(?:(?:(?:can|could|would)\s+you\s+)?(?:please[, ]+)?(?:use|capture|review|import|add)\s+"
        + @"(?:that|the\s+(?:earlier|previous))\s+(?<kind>soil|(?:irrigation\s+)?water)\s+(?:report|test(?:\s+results)?|analysis|results)\s+"
        + @"(?:as\s+(?:a\s+)?plan\s+input|(?:as\s+a\s+reference\s+)?(?:in|for|into|to)\s+this\s+(?:fertili[sz]er\s+)?(?:plan|draft))"
        + @"|(?:bitte[, ]+)?(?:übernimm|verwende)\s+(?:diesen|diese|den vorherigen|die vorherige)\s+(?<germanKind>boden|wasser)"
        + @"(?:bericht|test|analyse)\s+(?:als planungsgrundlage|für diesen (?:düngeplan|entwurf)))\s*[.!?]?\s*$";

    public static string? ReadKind(string question)
    {
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));
        if (!match.Success) return null;
        var kind = match.Groups["kind"].Success ? match.Groups["kind"].Value : match.Groups["germanKind"].Value;
        return kind.Equals("soil", StringComparison.OrdinalIgnoreCase) || kind.Equals("boden", StringComparison.OrdinalIgnoreCase)
            ? "soil" : "water";
    }
}
