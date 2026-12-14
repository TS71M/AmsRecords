using AmsRecords.Ibus;

namespace AmsRecords.Assistant;

public sealed record AssistantCapabilityReview(string Module, string Action)
{
    public static IReadOnlyList<string> Modules { get; } = ModuleAccessCatalog.All.Select(module => module.Key).ToArray();

    public static IReadOnlyList<string> Actions { get; } =
        ["read", "analyze", "compare", "create", "edit", "schedule", "import", "export", "navigate", "manage-access"];

    public static AssistantCapabilityReview? FromLabels(string? module, string? action)
        => module is not null && action is not null && Modules.Contains(module, StringComparer.Ordinal)
            && Actions.Contains(action, StringComparer.Ordinal)
            ? new(module, action) : null;
}
