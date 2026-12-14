using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantProductSiteCommand
{
    const RegexOptions ProductSiteWords = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const string ProductSiteCommandStart = @"(?:\A|[.!?]\s+)\s*(?:(?:please|bitte)\s+)?";
    const string ProductSiteInstructionPattern = ProductSiteCommandStart + @"(?<creation>(?:create|prepare|erstelle|bereite)\s+[^!?]{1,300}?\s+(?:and|und)\s+)?"
        + """
        (?:(?:restrict|limit)\s+(?<product>[^!?]+?)\s+to\s+|(?:make|set)\s+(?<product>[^!?]+?)\s+available\s+(?:only\s+)?(?:at|on|for)\s+|only\s+(?:allow|use)\s+(?<product>[^!?]+?)\s+(?:at|on|for)\s+|(?:allow|use)\s+(?<product>[^!?]+?)\s+only\s+(?:at|on|for)\s+|beschränk\w*\s+(?<product>[^!?]+?)\s+auf\s+|(?:mach\w*|setz\w*|verwende|erlaube)\s+(?<product>[^!?]+?)\s+(?:nur|ausschließlich)\s+(?:auf|in|für|an)\s+)(?<sites>[^!?]+?)\s*[.!]?\s*$
        """;

    const string ProductSiteDeltaPattern = ProductSiteCommandStart
        + @"(?:(?<add>add)\s+(?<sites>[^!?]+?)\s+to|(?<remove>remove)\s+(?<sites>[^!?]+?)\s+from)\s+(?:the\s+)?(?:site list|site availability|(?:allowed|available|permitted)\s+(?:sites|fields|facilities|courses))\s+(?:for|of)\s+(?<product>[^!?]+?)\s*[.!]?\s*$";
    const string GermanProductSiteDeltaPattern = ProductSiteCommandStart
        + @"(?:(?<add>füge)\s+(?<sites>[^!?]+?)\s+zur|(?<remove>entferne)\s+(?<sites>[^!?]+?)\s+aus der)\s+(?:Standortliste|Anlagenliste|Feldliste)\s+(?:von|für)\s+(?<product>[^!?]+?)(?(add)\s+hinzu)\s*[.!]?\s*$";
    const string ProductSiteAlsoPattern = ProductSiteCommandStart
        + @"(?:(?<add>also)\s+(?:allow|permit)\s+(?<product>[^!?]+?)\s+(?:at|on|for)|(?:allow|permit)\s+(?<product>[^!?]+?)\s+(?<add>also)\s+(?:at|on|for)|erlaube\s+(?<product>[^!?]+?)\s+(?<add>auch|zusätzlich)\s+(?:auf|in|für|an))\s+(?<sites>[^!?]+?)\s*[.!]?\s*$";
    public const string SwapPattern = ProductSiteCommandStart + @"(?<swap>(?:replace\s+(?<oldSites>[^!?\r\n]+?)\s+with\s+(?<sites>[^!?\r\n]+?)\s+in\s+(?:the\s+)?(?:site list|site availability|(?:allowed|available|permitted)\s+(?:sites|fields|facilities|courses))\s+(?:for|of)"
        + @"|ersetze\s+(?<oldSites>[^!?\r\n]+?)\s+durch\s+(?<sites>[^!?\r\n]+?)\s+in der\s+(?:standortliste|anlagenliste|feldliste)\s+(?:von|für)))\s+(?<product>[^!?\r\n]+?)\s*[.!]?\s*$";

    public static bool IsExplicit(string question) => Read(question, out _).Success;

    public static Match ReadRestriction(string question) => Regex.Match(question, ProductSiteInstructionPattern, ProductSiteWords);

    public static Match Read(string question, out bool delta)
    {
        var instruction = Regex.Match(question, SwapPattern, ProductSiteWords, TimeSpan.FromMilliseconds(100));
        if (!instruction.Success) instruction = Regex.Match(question, ProductSiteDeltaPattern, ProductSiteWords);
        if (!instruction.Success) instruction = Regex.Match(question, GermanProductSiteDeltaPattern, ProductSiteWords);
        if (!instruction.Success) instruction = Regex.Match(question, ProductSiteAlsoPattern, ProductSiteWords);
        delta = instruction.Success;
        return delta ? instruction : ReadRestriction(question);
    }
}
