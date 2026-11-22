using System.Text.RegularExpressions;
using static AmsRecords.WorkMessaging.WorkMessagingDtos;

namespace AmsRecords.WorkMessaging;

public sealed record AssistantWorkChatAddress(string Name, bool ChatOnly, bool PersonOnly)
{
    const string DraftLead = @"\A\s*(?:(?:please|bitte)\s+)?(?:(?:could|can) you\s+(?:please\s+)?)?"
        + @"(?:(?:draft|prepare|compose|write)\s+(?:a\s+)?(?:message|note)\b|(?:entwirf|verfasse|schreibe|formuliere)\s+(?:bitte\s+)?(?:eine\s+)?nachricht\b)";
    static readonly Regex Draft = new(DraftLead, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex AddressedDraft = new(DraftLead
        + @"\s+(?:(?<person>to|an)|for|für)\s+(?:(?:the|den)\s+)?"
        + @"(?<target>""[^""\r\n]{1,150}""|“[^”\r\n]{1,150}”|„[^“\r\n]{1,150}“|[^:\r\n?]{1,150}?)"
        + @"(?:\s*(?<chat>-chat)|\s+(?<chat>chat))?(?:\s*:\s*|\s+(?:saying|asking|to say|mit dem text)\s+)(?=\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool RequestsDraft(string question) => Draft.IsMatch(question);

    public static AssistantWorkChatAddress? Read(string question)
    {
        var match = AddressedDraft.Match(question);
        if (!match.Success) return null;
        var name = WorkFieldMessagingWorkspaceRules.NormalizeTitle(match.Groups["target"].Value.Trim().Trim('"', '“', '”', '„'));
        if (name.ToLowerInvariant() is "" or "this" or "current" or "this conversation" or "current conversation"
            or "dieser" or "diesen" or "diese unterhaltung") return null;
        var chat = match.Groups["chat"].Success;
        return new(name, chat, !chat && match.Groups["person"].Success);
    }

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
        => string.Equals(WorkFieldMessagingWorkspaceRules.NormalizeTitle(candidate), Name, StringComparison.OrdinalIgnoreCase);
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
