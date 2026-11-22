namespace AmsRecords.Areas;

public sealed record AreaTreatmentLinkRequest(string? Name, IReadOnlyList<Guid>? AreaPubIds,
    Guid? SourceAreaPubId = null,
    string? ExpectedPreviewToken = null, bool ConfirmAlignment = false, Guid? ExistingGroupPubId = null,
    bool Unlink = false, IReadOnlyList<Guid>? DeleteEntriesAreaPubIds = null);

public sealed record PlanTreatmentLinkMember(Guid AreaPubId, string Name);
public sealed record PlanTreatmentLinkGroup(Guid PubId, string Name, IReadOnlyList<PlanTreatmentLinkMember> Members);
public sealed record PlanTreatmentLinkSettings(Guid PlanPubId, Guid RevisionPubId, bool IsEditable,
    IReadOnlyList<PlanTreatmentLinkMember> Candidates, IReadOnlyList<PlanTreatmentLinkGroup> Groups, bool IsApproved = false);
public sealed record PlanTreatmentLinkSource(Guid PlanPubId, int Year, string Name);
public sealed record PlanTreatmentLinkSources(Guid FieldPubId, IReadOnlyList<PlanTreatmentLinkSource> Plans);

public sealed record AreaTreatmentLinkPreview(string Token, IReadOnlyList<AreaTreatmentLinkDraft> Drafts,
    bool CanEditPlanning, IReadOnlyList<AreaTreatmentLinkChange> Changes, string? AlignmentUnavailable = null, bool Mixed = false);

public sealed record AreaTreatmentLinkDraft(Guid RevisionPubId, string Name, int Year,
    IReadOnlyList<AreaTreatmentLinkZone> Zones, bool CanAlign);
public sealed record AreaTreatmentLinkZone(string Name, IReadOnlyList<Guid> Areas, IReadOnlyList<AreaTreatmentLinkRate> Rates);
public sealed record AreaTreatmentLinkRate(string Product, int? Week, decimal? Rate, string? Unit);
public sealed record AreaTreatmentLinkChange(string Area, string Product, int? Week, decimal? Before,
    decimal? After, string? Unit, string Kind);

public sealed record LinkedTreatmentSchedule(
    AmsRecords.ApplicationPlanner.ApplicationPlannerDtos.ApplicationPlanCalendarDto Calendar,
    AmsRecords.ApplicationPlanner.PlannerAllocationDto Allocation, bool Mixed,
    IReadOnlyList<AmsRecords.ApplicationPlanner.PlannerSeasonProductOptionDto>? ProductChoices = null,
    string? EditRestriction = null);
