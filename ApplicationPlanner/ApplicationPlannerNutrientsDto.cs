using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record ApplicationPlannerNutrientsDto(Guid RevisionPubId,
    ApplicationPlanZoneSummaryDto Zone, ApplicationZonePerformanceDto? Performance,
    PlannerAllocationGrowthGuidanceDto? GrowthGuidance = null, string? GrowthGuidanceToken = null,
    string? GrowthGuidanceStatus = null, IReadOnlyList<Guid>? ReferenceSurfacePubIds = null,
    PlannerMlsnPotassiumCheckDto? PotassiumCheck = null, IReadOnlyList<PlannerSoilStandard>? SoilStandards = null,
    IReadOnlyList<PlannerSoilAreaAveragesDto>? SoilAreaAverages = null);

public sealed record PlannerSoilAreaAveragesDto(Guid AreaPubId, string Name, int IncludedSurfaceCount,
    IReadOnlyList<PlannerAreaSoilAverageDto> SoilAverages);

public sealed record PlannerMlsnPotassiumCheckDto(DateTime SampleDate, string SurfaceName, decimal SoilPotassiumMgPerKg,
    decimal ScheduledNitrogenGramsPerM2, decimal NitrogenToPotassiumRatio, decimal EstimatedPotassiumGramsPerM2,
    decimal ScheduledPotassiumGramsPerM2, bool IsSingleSurface);
