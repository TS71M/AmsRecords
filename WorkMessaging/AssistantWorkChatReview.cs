using System.Text.RegularExpressions;
using static AmsRecords.WorkMessaging.WorkMessagingDtos;

namespace AmsRecords.WorkMessaging;

public sealed record AssistantWorkChatAddress(string Name, bool ChatOnly, bool PersonOnly)
{
    const string DraftLead = @"\A\s*(?:(?:please|bitte)\s+)?(?:(?:could|can) you\s+(?:please\s+)?)?"
        + @"(?:(?:draft|prepare|compose|write)\s+(?:a\s+)?(?:message|note)\b|(?:entwirf|verfasse|schreibe|formuliere)\s+(?:bitte\s+)?(?:eine\s+)?nachricht\b)";
    static readonly Regex Draft = new(DraftLead, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    const string ChatTitle = """(?:"[^"\r\n]{1,150}"|“[^”\r\n]{1,150}”|„[^“”\r\n]{1,150}[“”]|[^":“”„\r\n!?]{1,150}?)""";
    const string DictatedText = """(?:"(?<body>[^"]+)"|“(?<body>[^”]+)”|„(?<body>[^“”]+)[“”])""";
    const string QuotedReply = @"(?:\s*:\s*|\s+(?:saying|with(?:\s+the\s+exact\s+words)?|mit(?:\s+dem\s+text)?)\s*:?\s+)"
        + DictatedText + @"[.!?]?";
    const string LiteralReply = @"\s+(?:(?:using|with)\s+(?:(?:these|the)\s+)?exact\s+words|mit\s+genau\s+diesen\s+worten)"
        + @"(?:\s*:\s*|[.,]\s+)(?:" + DictatedText + """[.!?]?|(?<body>[^"“„\s][^\r\n]*?))""";
    const string ExactReply = "(?:" + QuotedReply + "|" + LiteralReply + ")";
    public const string AppendLead = @"^\s*(?:(?:please|bitte)\s+)?(?:(?:append|add)\s+to\s+(?:this|the current)\s+(?:message|draft)"
        + @"|ergänze\s+(?:diese\s+nachricht|diesen\s+entwurf))\b";
    static readonly Regex AppendRequest = new(AppendLead, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex ExactAppend = new(AppendLead + ExactReply + @"\s*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex LatestReply = new(
        @"\A\s*(?:(?:please\s+)?(?:(?:could|can) you\s+(?:please\s+)?)?(?:(?:draft|prepare|compose|write)\s+(?:a\s+)?(?:reply|response)|(?<direct>reply))\s+to\s+the\s+(?:latest|last)\s+(?:incoming\s+)?message"
        + @"(?:\s+in\s+(?:this\s+(?:chat|conversation)|(?:the\s+)?(?<replyChat>" + ChatTitle + @")\s+chat))?"
        + @"|(?:bitte\s+)?(?:(?:entwirf|verfasse|schreibe|formuliere)\s+(?:bitte\s+)?(?:eine\s+)?antwort|(?<direct>antworte))\s+auf\s+die\s+(?:letzte|neueste)\s+nachricht"
        + @"(?:\s+(?:in\s+diesem\s+chat|im\s+(?<replyChat>" + ChatTitle + @")(?:-chat|\s+chat)))?)"
        + @"(?(direct)" + ExactReply + @"|(?:[.!?]?|" + ExactReply + @"))\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex QuotedMessage = new(@"\A" + DictatedText + @"\s*\z", RegexOptions.CultureInvariant);
    static readonly Regex AddressedDraft = new(DraftLead
        + @"\s+(?:(?<person>to|an)|for|für)\s+(?:(?:the|den)\s+)?"
        + @"(?<target>""[^""\r\n]{1,150}""|“[^”\r\n]{1,150}”|„[^“\r\n]{1,150}“|[^:\r\n?]{1,150}?)"
        + @"(?:\s*(?<chat>-chat)|\s+(?<chat>chat))?(?:\s*:\s*|\s+(?:saying|asking|to say|mit dem text)\s+)(?=\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool RequestsDraft(string question) => Draft.IsMatch(question) || RequestsLatestReply(question);

    public static bool RequestsLatestReply(string question) => LatestReply.IsMatch(question);

    public static bool RequestsAppend(string question) => AppendRequest.IsMatch(question);

    public static string? ReadExactAppend(string question)
    {
        var body = ExactAppend.Match(question).Groups["body"];
        return body.Success && !string.IsNullOrWhiteSpace(body.Value) ? body.Value : null;
    }

    public static string? ReadExactLatestReply(string question)
    {
        var body = LatestReply.Match(question).Groups["body"];
        return body.Success && !string.IsNullOrWhiteSpace(body.Value) ? body.Value : null;
    }

    public static string? ReadExactDraft(string question)
    {
        var address = AddressedDraft.Match(question);
        if (ReadAddressedDraft(address) is null) return null;
        var body = QuotedMessage.Match(question[(address.Index + address.Length)..]).Groups["body"];
        return body.Success && !string.IsNullOrWhiteSpace(body.Value) ? body.Value : null;
    }

    public static AssistantWorkChatAddress? Read(string question)
    {
        var reply = LatestReply.Match(question).Groups["replyChat"];
        if (reply.Success)
            return new(ReadTitle(reply.Value), ChatOnly: true, PersonOnly: false);
        return ReadAddressedDraft(AddressedDraft.Match(question));
    }

    static AssistantWorkChatAddress? ReadAddressedDraft(Match match)
    {
        if (!match.Success) return null;
        var name = ReadTitle(match.Groups["target"].Value);
        if (name.ToLowerInvariant() is "" or "this" or "current" or "this conversation" or "current conversation"
            or "dieser" or "diesen" or "diese unterhaltung") return null;
        var chat = match.Groups["chat"].Success;
        return new(name, chat, !chat && match.Groups["person"].Success);
    }

    static string ReadTitle(string value)
        => WorkFieldMessagingWorkspaceRules.NormalizeTitle(value.Trim().Trim('"', '“', '”', '„'));

    public AssistantWorkChatScope? Resolve(WorkFieldMessagingWorkspaceDto workspace, Guid field, Guid actor)
    {
        if (field == Guid.Empty || workspace.FieldPubId != field) return null;
        var matches = workspace.ActiveConversations
            .Where(conversation => Matches(conversation, actor))
            .Select(conversation => AssistantWorkChatScope.Read(conversation, field, actor))
            .OfType<AssistantWorkChatScope>().Take(2).ToArray();
        return matches is [var exact] ? exact : null;
    }

    public bool Matches(WorkConversationDto conversation, Guid actor)
    {
        var recipientName = conversation.Participants.Where(participant => participant.UserPubId != actor).Take(2).ToArray()
            is [var recipient] ? recipient.DisplayName : null;
        return Matches(conversation.Title, conversation.Type, recipientName);
    }

    public bool Matches(string title, string type, string? recipientName)
        => !PersonOnly && (EqualsName(title) || EqualsName(type))
            || !ChatOnly && !type.Equals("team", StringComparison.OrdinalIgnoreCase)
                && recipientName is not null && EqualsName(recipientName);

    bool EqualsName(string candidate)
        => Name.Length != 0 && string.Equals(WorkFieldMessagingWorkspaceRules.NormalizeTitle(candidate), Name, StringComparison.OrdinalIgnoreCase);
}

public sealed record AssistantWorkChatScope(Guid Conversation, string Title, string Type, string AudienceToken)
{
    public static AssistantWorkChatScope? Read(WorkConversationDto conversation, Guid field, Guid actor)
    {
        if (field == Guid.Empty || actor == Guid.Empty || conversation.PubId == Guid.Empty
            || !WorkFieldMessagingWorkspaceRules.IsConversationInFieldScope(conversation, field)
            || WorkFieldMessagingWorkspaceRules.IsReviewConversation(conversation)
            || conversation.Participants.Count is < 2 or > 50
            || !conversation.Participants.Any(participant => participant.UserPubId == actor))
            return null;
        var audience = WorkFieldMessagingWorkspaceRules.AudienceToken(conversation.Participants
            .Where(participant => participant.UserPubId != actor).Select(participant => participant.UserPubId));
        return new(conversation.PubId, conversation.Title, conversation.Type, audience);
    }
}
