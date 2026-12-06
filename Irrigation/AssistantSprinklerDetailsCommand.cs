using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using static AmsRecords.Irrigation.IrrigationDtos;

namespace AmsRecords.Irrigation;

public abstract record AssistantSprinklerDetailsCommand(string? Identifier)
{
    public sealed record Arc(string? Identifier, decimal Degrees) : AssistantSprinklerDetailsCommand(Identifier);
    public sealed record Rename(string? Identifier, string NewIdentifier) : AssistantSprinklerDetailsCommand(Identifier)
    {
        public bool Conflicts(Guid surface, Guid current, IEnumerable<SurfaceSprinklerDto> inventory) =>
            inventory.Any(item => item.PubId != current && item.SurfacePubId == surface
                && string.Equals(item.Identifier.Trim(), NewIdentifier, StringComparison.OrdinalIgnoreCase));
    }
    public sealed record Notes(string? Identifier, string Text, bool Append) : AssistantSprinklerDetailsCommand(Identifier)
    {
        public string? Apply(string? existing, int limit, string? lineSeparator = null)
        {
            var prior = Append ? existing?.TrimEnd() : null;
            var result = string.IsNullOrWhiteSpace(prior) ? Text : prior + (lineSeparator ?? Environment.NewLine) + Text;
            return result.Length <= limit ? result : null;
        }
    }

    const string IdentifierPattern = @"(?<id>[^\r\n!?;]{1,80}?)";
    const string EnglishTarget = @"(?:\s+(?:for|of)\s+(?:this\s+sprinkler|sprinkler\s+" + IdentifierPattern + "))?";
    const string GermanTarget = @"(?:\s+(?:für|von)\s+(?:diesen\s+regner|diesem\s+regner|regner\s+" + IdentifierPattern + "))?";
    const string DegreesPattern = @"(?<degrees>[0-9]{1,3}(?:[.,][0-9])?|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")\s*(?:°|degrees?|grad)";
    const string ArcLead = @"(?:(?:please\s+)?(?:set|change|correct)\s+(?:the\s+)?(?:spray\s+)?arc|(?:bitte\s+)?(?:setze|ändere|korrigiere)\s+(?:den\s+)?(?:beregnungswinkel|sektor))\b";
    const string NotesLead = @"(?:(?:please\s+)?(?:replace\s+(?:the\s+)?notes|add\s+(?:a\s+)?note)|(?:bitte\s+)?(?:ersetze\s+(?:die\s+)?notizen|ergänze\s+(?:eine\s+)?notiz))\b";
    const string EnglishRename = @"(?:please\s+)?rename\s+(?:(?:this|the)\s+)?sprinkler";
    const string GermanRename = @"(?:bitte\s+)?benenne\s+(?:(?:diesen|den)\s+)?regner";
    const string RenameLead = "(?:" + EnglishRename + "|" + GermanRename + @")\b";
    const string NewIdentifierPattern = @"(?:[""„“](?<new>[^""„“”\r\n]{1,80})[""“”]|(?<new>[\p{L}\p{N}][\p{L}\p{N}_-]{0,79}))";
    public const string ArcRequestLeadPattern = @"^\s*" + ArcLead;
    public const string DetailsRequestLeadPattern = @"^\s*(?:" + ArcLead + "|" + NotesLead + "|" + RenameLead + ")";
    public const string MissingTargetPrompt = "Which sprinkler should I update? Reply with “Use sprinkler” and its exact identifier.";
    public const string EditorQuestionLeadPattern = @"^(?:Set the spray arc to |Replace notes with |Add a note: |Rename this sprinkler to |Rename sprinkler “[^”\r\n]{1,80}”\.\s*$)";
    public const string ArcInstructionPrompt = "Give one spray arc between 0.1 and 360 degrees.";
    public const string NotesInstructionPrompt = "Give the exact text to add or replace in the sprinkler notes.";
    public const string RenameInstructionPrompt = "Give the exact new sprinkler identifier, using quotes if it contains spaces or punctuation.";
    public const string MissingRenamePrompt = "What is the new sprinkler identifier? Reply with “New identifier” followed by the exact value.";
    public const string RenameReplyLeadPattern = @"^\s*(?:new\s+identifier|neue\s+kennung)\b";
    public const string DuplicateIdentifier = "That identifier already exists on this surface. Review the saved sprinkler.";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex ArcInstruction = new(
        @"\A\s*(?:(?:please\s+)?(?:set|change|correct)\s+(?:the\s+)?(?:spray\s+)?arc" + EnglishTarget + @"\s+to\s+" + DegreesPattern +
        @"|(?:bitte\s+)?(?:setze|ändere|korrigiere)\s+(?:den\s+)?(?:beregnungswinkel|sektor)" + GermanTarget +
        @"\s+auf\s+" + DegreesPattern + @")\s*[.!]?\s*\z", Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex NotesInstruction = new(
        @"\A\s*(?:(?:please\s+)?(?:set|replace)\s+(?:the\s+)?notes" + EnglishTarget + @"\s+(?:to|with)\s+" +
        @"|(?:please\s+)?(?<append>add)\s+(?:a\s+)?note(?:\s+to\s+(?:this\s+sprinkler|sprinkler\s+" + IdentifierPattern + @"))?\s*:\s*" +
        @"|(?:bitte\s+)?(?:setze|ersetze)\s+(?:die\s+)?notizen" + GermanTarget + @"\s+auf\s+" +
        @"|(?:bitte\s+)?(?<append>ergänze)\s+(?:eine\s+)?notiz" + GermanTarget + @"\s*:\s*)(?<text>.+?)\s*\z",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex RenameInstruction = new(
        @"\A\s*(?:" + EnglishRename + @"(?:\s+" + IdentifierPattern + @")?\s+to\s+" + NewIdentifierPattern
        + "|" + GermanRename + @"(?:\s+" + IdentifierPattern + @")?\s+in\s+" + NewIdentifierPattern
        + @"\s+um)\s*[.!]?\s*\z", Options, TimeSpan.FromMilliseconds(100));
    const string MissingRenameIdentifier = @"(?:[""„“](?<quoted>[^""„“”\r\n]{1,80})[""“”]|" + IdentifierPattern + ")";
    static readonly Regex MissingRename = new(
        @"\A\s*(?:" + EnglishRename + @"(?:\s+(?!to(?:\s|[.!]|\z))" + MissingRenameIdentifier + @")?(?:\s+to)?"
        + "|" + GermanRename + @"(?:\s+" + MissingRenameIdentifier + @")?\s+um)\s*[.!]?\s*\z",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex RenameReply = new(
        RenameReplyLeadPattern + @"\s*:?\s+" + NewIdentifierPattern + @"\s*[.!]?\s*\z",
        Options, TimeSpan.FromMilliseconds(100));

    public static bool TryReadMissingRename(string question, out string? identifier)
    {
        identifier = null;
        if (question.Length > 200 || Read(question) is not null || MissingRename.Match(question) is not { Success: true } match)
            return false;
        if (match.Groups["quoted"] is { Success: true } quoted)
        {
            identifier = quoted.Value.Trim();
            return identifier.Length > 0 && !identifier.Any(char.IsControl);
        }
        return TryReadIdentifier(match, out identifier)
            && (identifier is null || !identifier.Any(char.IsControl) && !Regex.IsMatch(identifier, @"(?:^|\s)(?:to|in)(?:\s|$)", Options));
    }

    public static string? ReadRenameReply(string question) => question.Length <= 115
        && RenameReply.Match(question) is { Success: true } match ? ReadNewIdentifier(match) : null;
    public static bool IsRenameReply(string question) => Regex.IsMatch(question, RenameReplyLeadPattern, Options);

    public static string? MissingRenameEditorQuestion(string identifier)
    {
        if (identifier.IndexOfAny(['"', '„', '“', '”']) >= 0) return null;
        var question = $"Rename sprinkler “{identifier}”.";
        return TryReadMissingRename(question, out var original) && original == identifier ? question : null;
    }

    public static bool IsArcRequest(string question) => Regex.IsMatch(question, ArcRequestLeadPattern, Options);
    public static bool IsRenameRequest(string question) => Regex.IsMatch(question, @"\A\s*" + RenameLead, Options);
    public static bool IsDetailsRequest(string question) => Regex.IsMatch(question, DetailsRequestLeadPattern, Options);
    public static string InstructionPrompt(string question) => IsArcRequest(question) ? ArcInstructionPrompt
        : IsRenameRequest(question) ? RenameInstructionPrompt : NotesInstructionPrompt;

    public string ToEditorQuestion() => this switch {
        Arc arc => $"Set the spray arc to {arc.Degrees.ToString(CultureInfo.InvariantCulture)} degrees.",
        Notes { Append: true } note => $"Add a note: {note.Text}",
        Notes note => $"Replace notes with {note.Text}",
        Rename rename => $"Rename this sprinkler to “{rename.NewIdentifier}”.",
        _ => throw new InvalidOperationException("Unsupported sprinkler detail.")
    };

    public static AssistantSprinklerDetailsCommand? Read(string question)
    {
        if (question.Length > 2150) return null;
        if (NotesInstruction.Match(question) is { Success: true } note && TryReadIdentifier(note, out var noteId))
        {
            var value = note.Groups["text"].Value.Trim();
            return value.Length is > 0 and <= 2000 ? new Notes(noteId, value, note.Groups["append"].Success) : null;
        }
        if (question.Length > 200) return null;
        if (RenameInstruction.Match(question) is { Success: true } rename && TryReadIdentifier(rename, out var renameId))
        {
            return ReadNewIdentifier(rename) is { } replacement ? new Rename(renameId, replacement) : null;
        }
        var arc = ArcInstruction.Match(AssistantSpokenNumbers.NormalizeDecimals(question));
        if (!arc.Success || !TryReadIdentifier(arc, out var arcId)) return null;
        var valueText = arc.Groups["degrees"].Value;
        decimal? degrees = decimal.TryParse(valueText.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var digits)
            ? digits : AssistantSpokenNumbers.ReadCardinalPhrase(valueText);
        return degrees is > 0 and <= 360 ? new Arc(arcId, degrees.Value) : null;
    }

    static string? ReadNewIdentifier(Match match)
    {
        var value = match.Groups["new"].Value.Trim();
        return value.Length > 0 && !value.Any(char.IsControl) ? value : null;
    }

    static bool TryReadIdentifier(Match match, out string? identifier)
    {
        var group = match.Groups["id"];
        identifier = group.Success ? group.Value.Trim().Trim('"', '„', '“', '”').Trim() : null;
        return identifier is null || identifier.Length > 0;
    }
}
