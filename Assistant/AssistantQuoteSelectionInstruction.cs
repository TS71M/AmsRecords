using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantQuoteSelectionInstruction(string? Supplier, string? Reason, string? Currency = null)
{
    // The rendered quotation forms use the same grammar to locate the offer for review.
    public const string Pattern = """^\s*(?:(?:please|bitte)\s+)?(?:(?:(?:choose|select|review)\s+(?:the\s+)?(?:quotation|quote|offer)\s+from|(?:wähle|prüfe)\s+(?:das\s+)?angebot\s+von)\s+(?<supplier>[^\r\n]+?)|(?:(?:choose|select|review)\s+(?:the\s+)?(?:lowest(?:-priced)?|cheapest)\s+(?:quotation|quote|offer)|(?:wähle|prüfe)\s+(?:das\s+)?günstigste\s+angebot)\s+in\s+(?<currency>[a-z]{3}))(?:\s*[,;]\s*(?:reason|grund|begründung)\s*:\s*(?<reason>[^\r\n]+))?\s*[.!]?\s*$""";

    public static AssistantQuoteSelectionInstruction? Parse(string question)
    {
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var name = match.Groups["supplier"].Value.Trim().Trim('"', '\'', '“', '”', '„').Trim();
        var reason = match.Groups["reason"].Success ? match.Groups["reason"].Value.Trim().Trim('"', '“', '”', '„').Trim() : null;
        if (match.Groups["currency"].Success) return new(null, reason, match.Groups["currency"].Value.ToUpperInvariant());
        return name.Length > 0 ? new(name, reason) : null;
    }
}
