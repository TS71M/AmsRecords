using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantBoundaryApprovalInstruction
{
    public const string Pattern = """^\s*(?:(?:please|bitte)\s+)?(?:(?:review\s+(?:the\s+)?)?(?:approve|approval\s+for)\s+(?:the\s+)?(?<english>current|latest|original)\s+(?:boundary|geometry)|(?:prüfe|genehmige)\s+(?:die\s+)?(?<german>aktuelle|neueste|ursprüngliche)\s+(?:grenze|geometrie))\s*[.!]?\s*$""";

    static readonly Regex Command = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool? SelectOriginal(string question)
    {
        var match = Command.Match(question);
        if (!match.Success) return null;
        return (match.Groups["english"].Value.ToLowerInvariant() == "original"
            || match.Groups["german"].Value.ToLowerInvariant() == "ursprüngliche");
    }
}
