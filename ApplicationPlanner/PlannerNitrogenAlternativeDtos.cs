using Lib.Planning;
using System.Text.Json.Serialization;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerNitrogenAlternativeProductDto(Guid ProductSnapshotPubId, decimal NitrogenSharePercent);
public sealed record PlannerNitrogenAlternativeOptionsDto(Guid ZonePubId, IReadOnlyList<Guid> SourceProductSnapshotPubIds,
    IReadOnlyList<PlannerNitrogenAlternativeProductDto> Products, DateOnly StartDate, DateOnly EndDate,
    int IntervalDays, decimal CutoffPercent = 40, string NitrogenBasis = "Annual",
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool FindCheaper = false)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GrowthScheduleSeason? Season { get; init; }
}

public sealed record PlannerGrassNitrogenComponentDto(string AreaName, string SpeciesName, decimal MixturePercent,
    decimal ReferenceGramsPerM2, decimal AnnualGrowthPercent, decimal ContributionGramsPerM2);

public sealed record PlannerGrassNitrogenBudgetDto(decimal TargetGramsPerM2, decimal RetainedGramsPerM2,
    DateOnly StopCrossingDate, IReadOnlyList<PlannerGrassNitrogenComponentDto> Components);
public sealed record PlannerNitrogenAlternativeProductPreviewDto(Guid ProductSnapshotPubId, string ProductName,
    FertilizerApplicationRateUnit RateUnit, FertilizerProductQuantityUnit Unit, decimal Quantity,
    ApplicationPlanProductGuidance.Analysis NitrogenAnalysis);
public sealed record PlannerNitrogenAlternativeNutrientDto(string Code, decimal? SourceGramsPerM2, decimal? ProposedGramsPerM2);
public sealed record PlannerNitrogenAlternativeMonthDto(DateOnly Month, decimal GrowthPotentialPercent,
    decimal SourceGramsPerM2, decimal ProposedGramsPerM2, int SourceApplicationDays, int ProposedApplicationDays);
public sealed record PlannerNitrogenAlternativePreviewDto(PlannerNitrogenAlternativeOptionsDto Options,
    decimal TreatedAreaM2, NitrogenAlternativeSchedule.Result Schedule,
    IReadOnlyList<Guid> ReplacedItemPubIds, IReadOnlyList<PlannerNitrogenAlternativeProductPreviewDto> Products,
    IReadOnlyList<PlannerNitrogenAlternativeNutrientDto> Nutrients, PlannerAllocationGrowthGuidanceDto GrowthGuidance,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlannerNitrogenAlternativeCostDto? CostComparison = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SaveUnavailableReason { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<PlannerNitrogenAlternativeMonthDto>? MonthlyNitrogen { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PlannerGrassNitrogenBudgetDto? GrassNitrogenBudget { get; init; }
}
public sealed record PlannerNitrogenAlternativeCostDto(StockFirstNitrogenCostSearch.Result Result, IReadOnlyDictionary<Guid, string> ProductNames)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<Guid, StockFirstNitrogenCostSearch.SupplyDates>? SupplyDates { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<Guid, StockFirstNitrogenCostSearch.CapturedStockBalance>? StockBalances { get; init; }
}
