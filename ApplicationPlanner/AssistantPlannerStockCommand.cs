using System.Text.RegularExpressions;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantPlannerStockCommand
{
    public const string CapturePackSizePrompt = "What is the size of each pack for the selected product? For example, 20 kg.";
    const string Amount = @"[^?!;\r\n]{1,120}?";

    public const string Pattern = @"^(?:(?:(?:frozen\s+)?stock(?:\s+balance)?|lagerbestand)(?:\s*:\s*|\s+(?:is|ist|beträgt)\s+)(?<stated>" + Amount
        + @")|(?:(?:i|we)\s+have|there (?:is|are))\s+(?<english>" + Amount
        + @")\s+in\s+stock|(?:wir\s+haben|ich\s+habe)\s+(?<german>" + Amount + @")\s+auf\s+lager)[.!]?\s*$";

    static readonly Regex Stock = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public const string NamedCapturePattern = @"^(?:(?:please\s+)?capture\s+(?<englishProduct>[^!?;\r\n]{1,220}?)\s+with\s+"
        + @"(?<englishStock>" + Amount + @")\s+(?:in|of)\s+stock|(?:bitte\s+)?erfasse\s+(?<germanProduct>[^!?;\r\n]{1,220}?)"
        + @"\s+mit\s+(?<germanStock>" + Amount + @")\s+(?:lagerbestand|auf\s+lager))[.!]?\s*$";

    static readonly Regex NamedCapture = new(NamedCapturePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public const string FrozenBalancePattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:set\s+(?:the\s+)?(?:frozen|captured)\s+(?:stock|inventory)(?:\s+balance)?\s+for\s+|"
        + @"setze\s+(?:den\s+)?(?:eingefrorenen|erfassten)\s+(?:bestand|lagerbestand)\s+(?:von|für)\s+)"
        + """(?<product>["“„][^"“”\r\n]{1,250}["“”]|[^"“”„\r\n;?]{1,250}?)\s+(?:to|auf)\s+(?<stock>"""
        + Amount + @")[.!]?\s*$";

    public static readonly Regex FrozenBalance = new(FrozenBalancePattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static string? ReadBalance(string question)
    {
        var match = Stock.Match(question.Trim());
        return match.Success ? match.Groups["stated"].Value + match.Groups["english"].Value + match.Groups["german"].Value : null;
    }

    public static (string Product, string Stock)? ReadNamedCapture(string question)
    {
        var match = NamedCapture.Match(question.Trim());
        if (!match.Success) return null;
        var english = match.Groups["englishProduct"].Success;
        return (match.Groups[english ? "englishProduct" : "germanProduct"].Value.Trim(' ', '"', '“', '”', '„'),
            match.Groups[english ? "englishStock" : "germanStock"].Value);
    }
}
