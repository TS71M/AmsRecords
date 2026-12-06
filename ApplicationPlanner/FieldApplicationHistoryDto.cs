using Lib.Planning;
using System.Text.Json.Serialization;
using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

/// <summary>Calendar-year actuals, including records with no planning context.
/// Null cost/analysis status means unavailable, not zero/complete.</summary>
public sealed record FieldApplicationHistoryDto(Guid FieldPubId, int Year, int Page,
    int PageSize, int TotalCount, IReadOnlyList<FieldApplicationHistoryRowDto> Rows,
    decimal RecordedCost = 0, IReadOnlyList<ApplicationExecutionNutrientTotalDto>? RecordedNutrients = null)
{
    // TotalCount remains the audit pagination count. Null supports older APIs;
    // zero explicitly means that no non-voided, unreplaced applications remain.
    public int? CurrentRecordCount { get; init; }
    [JsonIgnore] public FieldApplicationHistoryPeriod? Period { get; init; }
    [JsonIgnore] public FieldApplicationLocationEvidence? LocationEvidence { get; init; }
}

public sealed record FieldApplicationHistoryLocation(Guid PubId, bool IsSurface);

public sealed record FieldApplicationLocationEvidence(FieldApplicationHistoryLocation Location, string Name,
    int ConfirmedRecords, int SharedRecords, int UnresolvedRecords, int OtherLocationRecords);

public sealed record FieldApplicationHistoryPeriod(DateOnly From, DateOnly Through)
{
    public bool IsValid() => From.Year >= 1900 && Through.Year <= 2100
        && Through.DayNumber - From.DayNumber is >= 0 and <= 365;
}

public sealed record FieldApplicationHistoryRowDto(
    Guid ExecutionPubId, Guid? PassPubId, DateOnly Date,
    Guid? PlanPubId, string? PlanName, Guid? RevisionPubId, int? RevisionNumber,
    string ProductName, string ZoneName, decimal TreatedAreaM2,
    decimal Rate, FertilizerApplicationRateUnit? RateUnit,
    decimal Quantity, FertilizerProductQuantityUnit? QuantityUnit,
    decimal? Cost, bool? AnalysisComplete, string MachineName, decimal? CarrierVolumeLitres,
    string Notes, bool IsCurrent, bool IsVoided, Guid? ReplacesExecutionPubId,
    Guid? CorrectionPubId, string CorrectionReason,
    IReadOnlyList<ApplicationExecutionNutrientTotalDto> Nutrients,
    int? PlanYear = null, Guid? PlannedApplicationPubId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RecordedRateLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RecordedQuantityLabel = null)
{
    [JsonIgnore]
    public string? DisplayRateUnit => FertilizerRateDefinitions.Find(RateUnit)?.Unit.ToString() ?? RecordedRateLabel;
    [JsonIgnore]
    public string? DisplayQuantityUnit => QuantityUnit?.ToString() ?? RecordedQuantityLabel;

    public static FieldApplicationHistoryRowDto FromPlan(ApplicationExecutionHistoryRowDto row)
    {
        var rate = FertilizerRateDefinitions.FindRecorded(row.RateUnit);
        var legacyLabel = rate is null && !string.IsNullOrWhiteSpace(row.RateUnit)
            && !Enum.TryParse<FertilizerApplicationRateUnit>(row.RateUnit, out _) ? row.RateUnit : null;
        var quantity = Enum.TryParse<FertilizerProductQuantityUnit>(row.QuantityUnit, true, out var parsed)
            && Enum.IsDefined(parsed) ? parsed : (FertilizerProductQuantityUnit?)null;
        var legacyQuantity = quantity is null && !string.IsNullOrWhiteSpace(row.QuantityUnit)
            && !Enum.TryParse<FertilizerProductQuantityUnit>(row.QuantityUnit, out _) ? row.QuantityUnit : null;
        return new(row.PubId, row.ExecutionPassPubId, row.ExecutedLocalDate, row.PlanPubId, row.PlanName,
            row.RevisionPubId, row.RevisionNumber, row.ProductName, row.ZoneName, row.TreatedAreaM2,
            row.ActualRate, rate?.Unit, row.ProductQuantity, quantity, row.ActualCost, null,
            row.MachineryName, row.PassCarrierVolumeLitres, row.Notes, row.IsCurrent, row.IsVoided,
            row.ReplacesExecutionPubId, row.CorrectionPubId, row.CorrectionReason, row.Nutrients,
            row.PlanYear, row.PlannedApplicationPubId, legacyLabel, legacyQuantity);
    }
}
