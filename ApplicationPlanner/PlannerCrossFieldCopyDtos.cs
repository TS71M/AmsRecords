using System.Text.Json.Serialization;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerCrossFieldCopyRequest(Guid SourcePlanPubId, Guid SourceRevisionPubId, Guid DestinationFieldPubId,
    int DestinationYear, IReadOnlyDictionary<Guid, Guid>? Areas = null, IReadOnlyDictionary<Guid, Guid>? Products = null,
    bool UseSavedCalendarWindows = false)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool RequireApprovedSource { get; init; }
}

public sealed record PlannerCrossFieldCopyPreview(Guid SourceFieldPubId, string SourceField, Guid SourceRevisionPubId,
    Guid DestinationFieldPubId, string DestinationField, int DestinationYear, string PlanName,
    IReadOnlyList<PlannerCrossFieldProgramme> Programmes, IReadOnlyList<string> ReviewIssues, string? PreviewToken = null)
{
    public IReadOnlyList<PlannerCrossFieldFixedRateGroup> FixedRateGroups { get; init; } = [];
    public IReadOnlyList<PlannerCrossFieldMappingInput> AreaMappings { get; init; } = [];
    public IReadOnlyList<PlannerCrossFieldChoice> DestinationAreas { get; init; } = [];
    public IReadOnlyList<PlannerCrossFieldMappingInput> ProductMappings { get; init; } = [];
    public IReadOnlyList<PlannerCrossFieldChoice> DestinationProducts { get; init; } = [];
    public bool CanConfirmSavedCalendarWindows { get; init; }
}

public sealed record PlannerCrossFieldMappingInput(Guid SourceId, string Label, Guid? DestinationId = null);
public sealed record PlannerCrossFieldChoice(Guid DestinationId, string Label, string? Detail = null);

public sealed record CommitPlannerCrossFieldCopyDto(PlannerCrossFieldCopyRequest Request, string PlanName,
    string ExpectedPreviewToken, Guid OperationId);

public sealed record PlannerCrossFieldCopyResult(Guid PlanPubId, Guid RevisionPubId);

public sealed record PlannerCrossFieldProgramme(Guid SourceZonePubId, string SourceZone, Guid SourceProductSnapshotPubId,
    Guid DestinationProductPubId, string DestinationProduct, decimal DestinationAreaM2,
    IReadOnlyList<Guid> DestinationAreaPubIds, GrowthScheduleProgramme Rule, GrowthScheduleSeason? Season,
    GrowthScheduleWindow Window, FertilizerApplicationRateUnit RateUnit, IReadOnlyList<GrowthScaledNitrogenSchedule.Entry> Applications)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PlannerCrossFieldNitrogenComparison? NitrogenComparison { get; init; }
}

public sealed record PlannerCrossFieldNitrogenComparison(decimal SourceGramsPerM2, decimal DestinationGramsPerM2)
{
    public const string Summary = "Scheduled nitrogen in this programme is {0:0.####} g N/m² at the source and {1:0.####} g N/m² at the destination.";
}

public sealed record PlannerCrossFieldFixedRateGroup(Guid SourceZonePubId, string SourceZone, Guid SourceProductSnapshotPubId,
    Guid DestinationProductPubId, string DestinationProduct, decimal DestinationAreaM2, IReadOnlyList<Guid> DestinationAreaPubIds,
    FertilizerApplicationRateUnit RateUnit, IReadOnlyList<PlannerCrossFieldFixedRateEntry> Applications);

public sealed record PlannerCrossFieldFixedRateEntry(Guid SourceApplicationPubId, DateOnly Date, decimal Rate,
    FertilizerProductQuantity Quantity, string Category, string Reason);
