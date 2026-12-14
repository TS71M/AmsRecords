using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record ApplicationPlannerPrintProductDto(Guid PubId, IReadOnlyList<ApplicationPlanProductNutrientSnapshotDto> Nutrients);
public sealed record ApplicationPlannerPrintDetailsDto(Guid RevisionPubId, Guid ZonePubId,
    IReadOnlyList<ApplicationPlannerPrintProductDto> Products, ApplicationZonePerformanceDto? Performance,
    [property: System.Text.Json.Serialization.JsonIgnore] IReadOnlyList<Lib.Planning.ApplicationPlanMonthlyNutrients.Month>? AllocatedMonthlyNutrients = null,
    [property: System.Text.Json.Serialization.JsonIgnore] IReadOnlyList<ApplicationPlanZoneNutrientTargetDto>? NutrientTargets = null);
