using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantReceiptReasonCommand(string? Line, string Reason)
{
    const string OptionalRequest = @"(?:(?:please|bitte)\s+)?";
    const string EnglishReceipt = @"(?:record|log|prepare|enter|make)\s+(?:a\s+|the\s+)?(?:delivery|receipt)";
    const string GermanReceipt = @"(?:erfasse|buche)\s+(?:eine\s+|die\s+)?lieferung";
    public const string DeliveryOrderLeadPattern = @"^\s*" + OptionalRequest + "(?:" + EnglishReceipt
        + @"\s+(?:for|on|against)\s+(?:the\s+)?(?:purchase\s+)?order|" + GermanReceipt
        + @"\s+(?:für|zu)\s+(?:die\s+|der\s+)?bestellung)\s+";
    public const string LeadPattern = @"^\s*(?:(?:rejection\s+reason|reason\s+for\s+rejection)(?:\s+for\s+[^:\r\n]{1,160})?"
        + @"|(?:ablehnungsgrund|grund\s+für\s+die\s+ablehnung)(?:\s+für\s+[^:\r\n]{1,160})?)\s*:";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Explicit = new(@"\A\s*(?:(?:rejection\s+reason|reason\s+for\s+rejection)(?:\s+for\s+(?<line>[^:\r\n]{1,160}))?"
        + @"|(?:ablehnungsgrund|grund\s+für\s+die\s+ablehnung)(?:\s+für\s+(?<line>[^:\r\n]{1,160}))?)\s*:\s*(?<reason>[^\r\n]{1,500})\s*\z",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex Continuation = new(@"\AContinue filling the missing values in this form\.\r?\nOriginal request: "
        + OptionalRequest + "(?:" + EnglishReceipt + "|" + GermanReceipt + @")\b[^\r\n]*\r?\nUser reply: (?<reason>[^\r\n]{1,500})\z",
        Options, TimeSpan.FromMilliseconds(100));

    public static bool IsExplicit(string question) => question.Length <= 700 && Regex.IsMatch(question, LeadPattern, Options);

    public static AssistantReceiptReasonCommand? Read(string question)
    {
        if (question.Length > 4000) return null;
        var match = IsExplicit(question) ? Explicit.Match(question) : Continuation.Match(question);
        if (!match.Success) return null;
        var reason = match.Groups["reason"].Value.Trim();
        if (reason.Length == 0 || reason.Any(char.IsControl)) return null;
        if (!match.Groups["line"].Success) return new(null, reason);
        var line = match.Groups["line"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return line.Length > 0 && !line.Any(char.IsControl) ? new(line, reason) : null;
    }
}
