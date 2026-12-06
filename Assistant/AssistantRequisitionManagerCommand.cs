using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantRequisitionManagerCommand
{
    public const string Pattern = @"^\s*(?:(?:please|bitte)\s+)?(?:assign\s+this\s+(?:purchase\s+)?requisition\s+to\s+(?<manager>[^;!?\r\n]{1,150}?)|weise\s+(?:bitte\s+)?diese\s+(?:bestell)?anforderung\s+(?<manager>[^;!?\r\n]{1,150}?)\s+zu)\s*[.!]?\s*$";
    const string Reference = @"(?:""[^""\r\n]{1,100}""|“[^”\r\n]{1,100}”|„[^“”\r\n]{1,100}[“”]|[^\s;!?""“”„]{1,100})";
    public const string NamedPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:assign\s+(?:purchase\s+)?requisition\s+(?<reference>"
        + Reference + @")\s+to\s+(?<name>[^;!?\r\n]{1,150}?)|weise\s+(?:bitte\s+)?(?:die\s+)?(?:bestell)?anforderung\s+(?<germanReference>"
        + Reference + @")\s+(?<germanName>[^;!?\r\n]{1,150}?)\s+zu)\s*[.!]?\s*$";

    public static string? ReadManager(string question)
    {
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success && match.Groups["manager"].Value.Trim().Trim('"', '“', '”', '„').Trim() is { Length: > 0 } manager
            ? manager : null;
    }

    public static (string Reference, string Manager)? ReadNamed(string question)
    {
        var match = Regex.Match(question, NamedPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var reference = Unquote(match.Groups["reference"].Value + match.Groups["germanReference"].Value);
        var manager = Unquote(match.Groups["name"].Value + match.Groups["germanName"].Value);
        return reference.Length > 0 && manager.Length > 0 ? (reference, manager) : null;
    }

    public static bool MatchesReference(string input, string? reference, Guid requisitionId)
        => string.Equals(input, reference?.Trim(), StringComparison.OrdinalIgnoreCase)
            || Guid.TryParse(input, out var id) && id == requisitionId;

    static string Unquote(string value) => value.Trim().Trim('"', '“', '”', '„').Trim();
}
