using System.Text.RegularExpressions;

namespace AmsRecords.Irrigation;

public sealed record AssistantSprinklerRecordingCommand(string? Identifier, string? Surface, string? Notes)
{
    const string EnglishLead = @"(?:please\s+)?(?:record|add|create)\s+(?:(?:a|the)\s+)?(?:new\s+)?sprinkler";
    const string GermanLead = @"(?:bitte\s+)?(?:erfasse|erstelle)\s+(?:(?:einen|den)\s+)?(?:neuen\s+)?regner";
    public const string RequestLeadPattern = @"^\s*(?:" + EnglishLead + "|" + GermanLead + @")\b";
    public const string IdentifierReplyPattern = @"^\s*(?:sprinkler\s+identifier|regnerkennung)\b";
    public const string IdentifierPrompt = "What is the new sprinkler identifier? Reply with “Sprinkler identifier” followed by the exact value.";
    public const string InstructionPrompt = "Give the exact sprinkler identifier and any notes to record.";

    const string IdentifierPattern = @"(?:[""„“](?<identifier>[^""„“”\r\n]{1,80})[""“”]|(?<identifier>[\p{L}\p{N}][\p{L}\p{N}_-]{0,79}))";
    const string SurfacePattern = @"(?<surface>[^\r\n;!?]{1,100}?)";
    const string NotesPattern = @"(?<notes>[^\r\n]{1,2000}?)";
    const string End = @"\s*[.!]?\s*\z";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Request = new(RequestLeadPattern + @"(?:\s+(?!(?:on|with|auf|mit)\b)" + IdentifierPattern + ")?"
        + @"(?:\s+(?:on|auf)\s+" + SurfacePattern + @")?(?:\s+(?:with\s+notes|mit\s+notiz(?:en)?)\s*:?\s+" + NotesPattern + ")?" + End,
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex IdentifierReply = new(IdentifierReplyPattern + @"\s*:?\s+" + IdentifierPattern + End,
        Options, TimeSpan.FromMilliseconds(100));

    public static bool IsRequest(string question) => Regex.IsMatch(question, RequestLeadPattern, Options);
    public static bool IsIdentifierReply(string question) => Regex.IsMatch(question, IdentifierReplyPattern, Options);

    public static AssistantSprinklerRecordingCommand? Read(string question)
    {
        if (question.Length > 2240 || Request.Match(question) is not { Success: true } match) return null;
        var identifier = ReadIdentifier(match);
        if (match.Groups["identifier"].Success && identifier is null) return null;
        var surface = match.Groups["surface"].Value.Trim().Trim('"', '„', '“', '”').Trim();
        var notes = match.Groups["notes"].Value.Trim();
        return new(identifier, surface.Length == 0 ? null : surface, notes.Length == 0 ? null : notes);
    }

    public static string? ReadIdentifierReply(string question) => question.Length <= 110
        && IdentifierReply.Match(question) is { Success: true } match ? ReadIdentifier(match) : null;

    static string? ReadIdentifier(Match match)
    {
        var identifier = match.Groups["identifier"].Value.Trim();
        return identifier.Length > 0 && !identifier.Any(char.IsControl) ? identifier : null;
    }
}
