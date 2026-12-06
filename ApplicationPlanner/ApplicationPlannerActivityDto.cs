using Lib.Planning;
using System.Text.Json.Serialization;
using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record ApplicationActivityProductOption(Guid PubId, string ProductName, string RateUnitLabel,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] FertilizerApplicationRateUnit? RateUnit = null);
public sealed record ApplicationPlannerActivityDto(Guid PlanPubId, Guid RevisionPubId,
    ApplicationPlannerStatsDto Stats, IReadOnlyList<ApplicationPlanItemSummaryDto> UpcomingApplications,
    IReadOnlyList<ApplicationActivityProductOption> ProductSnapshots, int Page, int PageSize, int TotalCount);
