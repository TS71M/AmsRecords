using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantPlannerLabReferenceCommand
{
    public const string Pattern = @"^\s*(?:(?:please[, ]+)?(?:use|capture|review|import)\s+(?:that|the (?:earlier|previous))\s+(?<kind>soil|water)\s+(?:report|test|analysis)\s+(?:as (?:a )?plan input|(?:in|for|into) this (?:fertili[sz]er )?(?:plan|draft))|(?:bitte[, ]+)?(?:übernimm|verwende)\s+(?:diesen|diese|den vorherigen|die vorherige)\s+(?<kind>boden|wasser)(?:bericht|test|analyse)\s+(?:als planungsgrundlage|für diesen (?:düngeplan|entwurf)))\s*[.!]?\s*$";

    public static string? ReadKind(string question)
        => Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Groups["kind"].Value.ToLowerInvariant() switch
        {
            "soil" or "boden" => "soil",
            "water" or "wasser" => "water",
            _ => null
        };
}
