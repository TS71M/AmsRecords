using Lib.Planning;
using System.Text.Json.Serialization;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerGrowthScheduleRequestDto(PlannerAllocationScopeDto Scope, string ExpectedCalendarToken,
    DateOnly StartDate, DateOnly EndDate, decimal NitrogenAtFullGrowthGramsPerM2,
    decimal CutoffPercent, decimal TreatedAreaM2, int IntervalDays = 14,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool AdjustExisting = false)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GrowthScheduleProgramme? ExpectedSourceProgramme { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GrowthScheduleSeason? Season { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FixedSeasonProgramme? FixedProgramme { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ReplaceFixedSeason { get; init; }
}
public sealed record PlannerGrowthScheduleEntryDto(DateOnly Date, int IsoWeek, decimal GrowthPotentialPercent,
    decimal RequestedNitrogenGramsPerM2, decimal DeliveredNitrogenGramsPerM2, decimal Rate,
    decimal ProductQuantity, bool BelowCutoff);
public sealed record PlannerGrowthSchedulePreviewDto(PlannerGrowthScheduleRequestDto Request,
    string ProductName, FertilizerProductQuantityUnit Unit, FertilizerApplicationRateUnit RateUnit,
    PlannerAllocationGrowthGuidanceDto GrowthGuidance, bool AddsProductToZone,
    IReadOnlyList<PlannerGrowthScheduleEntryDto> Entries, string PreviewToken = "", int OtherPlannedProducts = 0,
    ApplicationPlanProductGuidance.Analysis? NitrogenAnalysis = null, decimal? DensityKgPerLitre = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<PlannerGrowthScheduleReplacedEntryDto>? ReplacedEntries = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GrowthScheduleProgramme? PreviousProgramme = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? DeliveredFixedDose = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GrowthScheduleSeason? PreviousSeason { get; init; }

    [JsonIgnore]
    public DateOnly? EarlierMidpointDate
        => Request.FixedProgramme is { ApplicationCount: 3 } && Entries is [var first, var middle, var last]
            && middle.Date > first.Date && last.Date.DayNumber - middle.Date.DayNumber == middle.Date.DayNumber - first.Date.DayNumber + 1
            ? middle.Date : null;
}
public sealed record PlannerGrowthScheduleReplacedEntryDto(Guid PlanItemPubId, DateOnly Date, decimal Rate, decimal ProductQuantity,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RateUnit = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProductQuantityUnit = null);
public sealed record CommitPlannerGrowthScheduleDto(PlannerGrowthScheduleRequestDto Request, string ExpectedPreviewToken, Guid OperationId);
