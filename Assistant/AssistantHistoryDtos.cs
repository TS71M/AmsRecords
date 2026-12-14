using Lib.Routing;

namespace AmsRecords.Assistant;

public static class AssistantHistory
{
    public const string Route = "/" + ApiControllers.SupportAssistant + "/history";
    public const string SharedRoute = Route + "/shared";
    public const int BatchSize = 12;
    public const int PageSize = 25;
    public const int MessagePageSize = 100;
    public const int MaxMessageLength = 48000;
    public const int MaximumMessages = 10000;
}

public sealed record AssistantHistoryMessageDto(string Role, string Text);
public sealed record AssistantHistoryAppendDto(Guid Owner, int FirstPosition, IReadOnlyList<AssistantHistoryMessageDto> Messages);
public sealed record AssistantHistoryReceiptDto(int NextPosition);
public sealed record AssistantHistoryShareDto(int ReviewedMessageCount);
public sealed record AssistantHistorySummaryDto(Guid Id, DateTimeOffset CreatedUtc, DateTimeOffset UpdatedUtc,
    int MessageCount, int SharedMessageCount, string Preview);
public sealed record AssistantHistoryDetailDto(AssistantHistorySummaryDto Conversation, int FirstPosition,
    IReadOnlyList<AssistantHistoryMessageDto> Messages);
