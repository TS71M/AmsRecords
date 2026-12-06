using System.Text.Json.Serialization;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public sealed record RecordApplicationPassExecutionDto(Guid AnnualPlanPubId, Guid RevisionPubId,
    Guid PlannedPassPubId, Guid SubmissionId, DateOnly ExecutedLocalDate,
    decimal ActualTreatedAreaM2, decimal? ActualCarrierVolumeLitres, Guid? MachineryPubId,
    IReadOnlyList<RecordApplicationPassProductDto> Products);

public sealed record RecordApplicationPassProductDto(Guid PlannedApplicationPubId, Guid? ActualProductPubId,
    decimal ActualRate, decimal ActualCost, bool CompletesPlannedApplication,
    [param: System.ComponentModel.DataAnnotations.MaxLength(2000)] string Notes,
    decimal? ActualProductQuantity = null, string? ActualProductQuantityUnit = null,
    [property: JsonPropertyName("enteredRate"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    EnteredApplicationRateDto? EnteredRate = null);

// This is an alternative to the legacy rate in the frozen product unit.
// A client sends zero in ActualRate when using this entry so older servers reject it.
public sealed record EnteredApplicationRateDto(decimal Amount, FertilizerApplicationRateUnit Unit);
