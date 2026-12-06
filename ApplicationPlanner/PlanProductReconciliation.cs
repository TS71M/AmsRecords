using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlanProductRowChoice(string Row, string Direction)
{
    public const string Draft = "draft";
    public const string Catalogue = "catalogue";
}

public sealed record PlanProductReconciliationRequest(Guid FieldPubId, int Year, Guid AnnualPlanPubId,
    Guid RevisionPubId, Guid ProductSnapshotPubId, IReadOnlyList<PlanProductRowChoice> Choices,
    decimal? DraftInventory, bool PreviewOnly = true, string? ReviewToken = null, string? ComparisonStamp = null);

public sealed record PlanProductReconciliationResult(string ReviewToken, ApplicationPlanSnapshotChangeResultDto? DraftImpact,
    UpdateApplicationPlanProductSnapshotDto? DraftProposal = null);
