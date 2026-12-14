using System.Text.RegularExpressions;
using AmsRecords.Assistant;
using static AmsRecords.SnagLists.SnagListDtos;

namespace AmsRecords.SnagLists;

public static class AssistantSnagAssignmentCommand
{
    public const string AskAssignee = "Who should be assigned to this snag? Reply with their exact name.";
    public const string RetryAssignee = "I could not find a unique eligible assignee for this snag. Give their exact name.";
    public const string Pattern = """^\s*(?:(?:please|bitte)[ ,]+)?(?:assign\s+(?:this snag|(?:the\s+)?snag\s+(?:["“](?<title>[^"“”\r\n]{1,45})["”]|(?<title_spoken>[^"“”;!?\r\n]{1,45}?)))(?:\s+to\b|(?=[\s.!?]*$))|(?<german>weise)\s+(?:diesen mangel|(?:den\s+)?mangel\s+(?:["„](?<title_de>[^"„“”\r\n]{1,45})["“”]|(?<title_spoken_de>[^"„“”;!?\r\n]{1,45}?)\s+an)))(?:\s+(?<name>[^;!?\r\n]{1,140}?)(?:\s+zu(?=[.!?]?\s*$))?)?\s*[.!?]?\s*$""";
    public const string AssigneeReplyPattern = """^\s*(?:(?<explicit>snag assignee|mangelzuweisung)\s*:\s*|(?!(?:show|tell|what|which|who|why|when|where|how|open|set|add|give|record|save|create|change|assign|compare|prepare|read|please|zeige|welche[rns]?|warum|wer|wie|wo|was|öffne|füge|speichere|weise|ändere|vergleiche|bitte)\b)(?=[^\s]+[ \t]+\p{L}))(?<name>[\p{L}\p{M}][\p{L}\p{M}'’.-]*(?:[ \t]+[\p{L}\p{M}][\p{L}\p{M}'’.-]*){0,7}?)\s*\.?\s*$""";
    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    static readonly Regex AssigneeReply = new(AssigneeReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static bool IsExplicitAssigneeReply(string question)
        => question.Length <= 160 && AssigneeReply.Match(question).Groups["explicit"].Success;

    public static (string? Title, string? Name)? Read(string question)
    {
        if (question.Length > 250 || Instruction.Match(question) is not { Success: true } match) return null;
        var title = new[] { "title", "title_spoken", "title_de", "title_spoken_de" }
            .Select(key => match.Groups[key]).FirstOrDefault(group => group.Success)?.Value.Trim();
        var name = match.Groups["name"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return title is not "" ? (title, name.Length == 0 || match.Groups["german"].Success && name.Equals("zu", StringComparison.OrdinalIgnoreCase) ? null : name) : null;
    }

    public static (Guid Id, string Name)? ReadReply(string question, IReadOnlyList<SupportAssistantMessageDto> history,
        Guid? field, Func<string, string> localize)
    {
        if (question.Length > 160 || AssigneeReply.Match(question) is not { Success: true } match || field is null) return null;
        var prior = history.LastOrDefault() is { Role: "user" } user && user.Content == question ? history.SkipLast(1) : history;
        var ask = localize(AskAssignee);
        var retry = localize(RetryAssignee);
        var prompt = prior.Reverse().Take(match.Groups["explicit"].Success ? 16 : 1).FirstOrDefault(message =>
            message is { Role: "assistant", ScopeKnown: true, RecordContinuationId: not null } && message.FieldPubId == field
            && (message.Content == ask || message.Content == retry));
        return prompt?.RecordContinuationId is { } id ? (id, match.Groups["name"].Value.TrimEnd('.')) : null;
    }

    public static SnagAssignableUserDto? FindAssignee(IEnumerable<SnagAssignableUserDto> eligible, string name)
        => eligible.Where(choice => choice.UserPubId is { } key && key != Guid.Empty
            && string.Equals(choice.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray()
            is [var match] ? match : null;
}
