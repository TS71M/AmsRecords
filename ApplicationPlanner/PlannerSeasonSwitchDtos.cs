namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerSeasonSwitchRequest(
    Guid FieldPubId, int Year, Guid ReplacementPlanPubId, DateOnly SwitchDate,
    string PlanName, Guid OperationId, string? ExpectedToken = null);

public sealed record PlannerSeasonSwitchDraft(Guid PlanPubId, Guid RevisionPubId);

public sealed record PlannerSeasonSwitchPreview(
    string CurrentPlan, string ReplacementPlan, int ReplacementRevision, DateOnly SwitchDate,
    int LinkedApplications, int FutureApplications, int FutureApplicationsReplaced,
    int RecordedAtOrAfterSwitch, int OpenPreparedPasses, string Token);

public sealed record PlannerSeasonSwitchHistory(DateOnly SwitchDate, int Total, IReadOnlyList<PlannerSeasonSwitchActual> Applications);

public sealed record PlannerSeasonSwitchActual(Guid RecordPubId, Guid OriginalPlanPubId, string OriginalPlanName,
    DateOnly Date, string Product, string Zone);
