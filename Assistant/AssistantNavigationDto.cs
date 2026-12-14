namespace AmsRecords.Assistant;

// Rendered, audited GET links. URLs stay in the originating browser, not the model.
public sealed record AssistantNavigationTargetDto(Guid Id, string Label, string Kind,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool TdrAnalysisFilters = false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool NextPendingProduct = false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool PlannerFrozenInputs = false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? PlannerCaptureProductName = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? ModuleFieldAccessKey = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool FieldApplicationCorrection = false,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool FieldApplicationHistoryDay = false)
{
    // Permission diagnostic hints from the rendered link. The destination still owns authorization.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? ModuleAccessKey { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ModuleScopeFieldId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantPlanningHubTargetDto? PlanningHub { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? PlanningHubYear { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlanningHubFilterFieldId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PlannerMlsn { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PlannerNutrientTarget { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerNutrientDensityProductId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerNutrientRateUnitProductId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerNutrientAdditionProductId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerNutrientCorrectionProductId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SoilStandardId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? LabRecordModuleKey { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantLabCorrectionHistoryTargetDto? LabCorrectionHistory { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantTurfCorrectionTargetDto? TurfCorrection { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? IrrigationSimulatorAreaId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SprinklerRecordId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SnagAssignmentId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WeatherLocationId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MachineryId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool WeatherLocationEntrance { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldProfileFieldId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GrowthFallbackAreaId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LeafNitrateAreaId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SoilSavedTestId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WaterSavedTestId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerFrozenAreaId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerFrozenProductId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SurfaceBatchEditor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? OrganizationLocationMenuId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ReceiptOrderLookup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool RequisitionManagerLookup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? ProductCompositionKind { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ProductSiteEditor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? PlannerLabKind { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantCatchCanActivationReviewDto? CatchCanActivation { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantBoundaryApprovalReviewDto? BoundaryApproval { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantGreenSpeedCorrectionTargetDto? GreenSpeedCorrection { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? GreenSpeedHistoryDay { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedHistoryFieldId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedHistoryFilterFieldId { get; init; }
}

public sealed record AssistantPlanningHubTargetDto(int Year, Guid FieldId, Guid? PlanId);
public sealed record AssistantCatchCanActivationReviewDto(Guid FieldId, Guid AreaId, Guid TestId, bool Active);
public sealed record AssistantBoundaryApprovalReviewDto(Guid FieldId, Guid SurfaceId, Guid RevisionId);
public sealed record AssistantRequisitionManagerTargetDto(Guid FieldId, Guid RequisitionId);
public sealed record AssistantGreenSpeedCorrectionTargetDto(Guid MeasurementId, DateOnly Day, DateTimeOffset MeasuredAt,
    bool UniqueHoleOnDay, bool UniqueSurfaceNameOnDay, bool UniqueHoleAtMinute = false, bool UniqueSurfaceNameAtMinute = false);
public sealed record AssistantNavigationSnapshotDto(Guid Id, IReadOnlyList<AssistantNavigationTargetDto> Targets)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ScheduledNutrientDensityChoices { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool GreenSpeedHistoryReview { get; init; }
}
public sealed record AssistantLabCorrectionHistoryTargetDto(Guid FieldId, string ModuleKey);
public sealed record AssistantTurfCorrectionTargetDto(Guid FieldId, string ModuleKey, DateOnly? Day = null, Guid? MeasurementId = null);

public sealed record AssistantNavigationPatchDto(Guid SnapshotId, Guid TargetId, bool ContinueFilling = false, bool ContinueNavigation = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WeatherLocationEditorId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerLabResultId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlannerFrozenProductId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MlsnZoneId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? NutrientTargetZoneId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? NutrientTargetResumeQuestion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SurfaceBatchAreaId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LeafNitrateSurfaceId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? MlsnResumeQuestion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? SoilCorrectionResumeQuestion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? WaterCorrectionResumeQuestion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? SprinklerPressureResumeQuestion { get; init; }
    public string? SprinklerDetailsResumeQuestion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ReceiptFieldId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ReceiptOrderId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantRequisitionManagerTargetDto? RequisitionManagerTarget { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductCompositionProductId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductSiteProductId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool OpenOrderDetails { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? GreenSpeedReviewDay { get; init; }
}
public static class AssistantNavigationPolicy
{
    public static bool Valid(AssistantNavigationSnapshotDto? snapshot) => snapshot is null
        || snapshot.Id != Guid.Empty && snapshot.Targets is { Count: > 0 and <= 40 }
        && snapshot.Targets.All(t => t is not null && t.Id != Guid.Empty && !string.IsNullOrWhiteSpace(t.Label)
            && t.Label.Length <= 160 && t.Kind is "page" or "form" or "menu"
            && (t.ModuleAccessKey is null || t.ModuleAccessKey.Length <= 50)
            && (t.ModuleScopeFieldId is null || t.ModuleAccessKey is not null && t.ModuleScopeFieldId != Guid.Empty)
            && (t.PlanningHub is null || t.PlanningHub is { Year: >= 1900 and <= 2100 } hub
                && hub.FieldId != Guid.Empty && hub.PlanId != Guid.Empty && t.Kind == (hub.PlanId.HasValue ? "page" : "form"))
            && (t.PlanningHubYear is null || t.PlanningHubYear is >= 1900 and <= 2100 && t.PlanningHub is null && t.Kind == "menu")
            && (t.PlanningHubFilterFieldId is null || t.PlanningHubYear.HasValue && t.PlanningHubFilterFieldId != Guid.Empty)
            && (!(t.TdrAnalysisFilters || t.NextPendingProduct) || t.Kind == "form")
            && (!t.PlannerFrozenInputs || t.Kind == "page")
            && (t.MachineryId is null || t.MachineryId != Guid.Empty && t.Kind == "form")
            && (!t.PlannerMlsn || t.Kind == "form" && !t.TdrAnalysisFilters && !t.NextPendingProduct && t.PlanningHub is null)
            && (!t.PlannerNutrientTarget || t.Kind == "form" && !t.PlannerMlsn && t.PlanningHub is null)
            && (t.PlannerNutrientDensityProductId is null || t.PlannerNutrientDensityProductId != Guid.Empty
                && t.Kind == "form" && !t.PlannerNutrientTarget && !t.PlannerFrozenInputs)
            && (t.PlannerNutrientAdditionProductId is null || t.PlannerNutrientAdditionProductId != Guid.Empty
                && t.Kind == "form" && !t.PlannerNutrientTarget && !t.PlannerFrozenInputs && t.PlannerNutrientDensityProductId is null)
            && (t.PlannerNutrientCorrectionProductId is null || t.PlannerNutrientCorrectionProductId != Guid.Empty
                && t.Kind == "form" && !t.PlannerNutrientTarget && !t.PlannerFrozenInputs
                && t.PlannerNutrientDensityProductId is null && t.PlannerNutrientAdditionProductId is null)
            && (t.PlannerNutrientRateUnitProductId is null || t.PlannerNutrientRateUnitProductId != Guid.Empty
                && t.Kind == "form" && !t.PlannerNutrientTarget && !t.PlannerFrozenInputs && t.PlannerNutrientDensityProductId is null
                && t.PlannerNutrientAdditionProductId is null && t.PlannerNutrientCorrectionProductId is null)
            && (t.SoilStandardId is null || t.SoilStandardId != Guid.Empty && t.Kind == "form")
            && (t.LabRecordModuleKey is null || t.Kind == "form"
                && t.LabRecordModuleKey is AmsRecords.Ibus.ModuleAccessCatalog.WaterTests or AmsRecords.Ibus.ModuleAccessCatalog.SoilTests)
            && (t.LabCorrectionHistory is null || t.Kind == "page" && t.LabCorrectionHistory is
                { FieldId: var labField, ModuleKey: AmsRecords.Ibus.ModuleAccessCatalog.WaterTests or AmsRecords.Ibus.ModuleAccessCatalog.SoilTests }
                && labField != Guid.Empty)
            && (t.TurfCorrection is null || t.TurfCorrection is { FieldId: var turfField,
                ModuleKey: AmsRecords.Ibus.ModuleAccessCatalog.CuttingHeight or AmsRecords.Ibus.ModuleAccessCatalog.ClippingVolume } turf
                && turfField != Guid.Empty && (t.Kind == "page" && turf.Day is null && turf.MeasurementId is null
                    || turf.Day is { Year: >= 1900 and <= 2100 } && (t.Kind == "menu" && turf.MeasurementId is null
                        || t.Kind == "form" && turf.MeasurementId.HasValue && turf.MeasurementId != Guid.Empty)))
            && (t.IrrigationSimulatorAreaId is null || t.IrrigationSimulatorAreaId != Guid.Empty && t.Kind == "form")
            && (t.SprinklerRecordId is null || t.SprinklerRecordId != Guid.Empty && t.Kind == "form")
            && (t.SnagAssignmentId is null || t.SnagAssignmentId != Guid.Empty && t.Kind == "form")
            && (t.WeatherLocationId is null || t.WeatherLocationId != Guid.Empty && t.Kind == "form")
            && (!t.WeatherLocationEntrance || t.Kind == "form" && t.WeatherLocationId is null)
            && (t.FieldProfileFieldId is null || t.FieldProfileFieldId != Guid.Empty && t.Kind == "form")
            && (t.GrowthFallbackAreaId is null || t.GrowthFallbackAreaId != Guid.Empty && t.Kind == "form" && t.FieldProfileFieldId is null)
            && (t.LeafNitrateAreaId is null || t.LeafNitrateAreaId != Guid.Empty && t.Kind == "form")
            && (t.SoilSavedTestId is null || t.SoilSavedTestId != Guid.Empty && t.Kind is "menu" or "form")
            && (t.WaterSavedTestId is null || t.WaterSavedTestId != Guid.Empty && t.SoilSavedTestId is null && t.Kind is "menu" or "form")
            && (t.PlannerFrozenAreaId is null || t.PlannerFrozenAreaId != Guid.Empty && t.Kind == "form")
            && (t.PlannerFrozenProductId is null || t.PlannerFrozenProductId != Guid.Empty && t.Kind == "form"
                && t.PlannerFrozenAreaId is null && t.PlannerNutrientDensityProductId is null && t.PlannerNutrientRateUnitProductId is null
                && t.PlannerNutrientAdditionProductId is null && t.PlannerNutrientCorrectionProductId is null && !t.PlannerNutrientTarget)
            && (!t.SurfaceBatchEditor || t.Kind == "form")
            && (t.OrganizationLocationMenuId is null || t.OrganizationLocationMenuId != Guid.Empty && t.Kind == "menu")
            && (!t.ReceiptOrderLookup || t.Kind == "form")
            && (!t.RequisitionManagerLookup || t.Kind == "form" && !t.ReceiptOrderLookup)
            && (t.ProductCompositionKind is null || t.Kind == "form" && t.ProductCompositionKind is "nutrient" or "supplement")
            && (!t.ProductSiteEditor || t.Kind == "form" && t.ProductCompositionKind is null && !t.ReceiptOrderLookup && !t.RequisitionManagerLookup)
            && (t.PlannerLabKind is null || t.Kind == "menu" && t.PlannerLabKind is "soil" or "water")
            && (t.CatchCanActivation is null || t.Kind == "page" && t.CatchCanActivation is { } calibration
                && calibration.FieldId != Guid.Empty && calibration.AreaId != Guid.Empty && calibration.TestId != Guid.Empty)
            && (t.BoundaryApproval is null || t.Kind == "page" && t.BoundaryApproval is { } approval
                && approval.FieldId != Guid.Empty && approval.SurfaceId != Guid.Empty && approval.RevisionId != Guid.Empty)
            && (!t.FieldApplicationCorrection || t.Kind == "page" && !t.PlannerFrozenInputs && t.ModuleFieldAccessKey is null)
            && (!t.FieldApplicationHistoryDay || t.Kind == "menu" && !t.PlannerFrozenInputs && t.ModuleFieldAccessKey is null)
            && (t.GreenSpeedHistoryFilterFieldId is null || snapshot.GreenSpeedHistoryReview && t.Kind == "menu"
                && t.GreenSpeedHistoryFilterFieldId != Guid.Empty && t.GreenSpeedHistoryDay is null)
            && (t.ModuleFieldAccessKey is null || t.Kind == "page" && !t.PlannerFrozenInputs
                && AmsRecords.Ibus.ModuleMenuCatalog.Modules.Any(module => module.Key == t.ModuleFieldAccessKey))
            && (t.PlannerCaptureProductName is null || t.PlannerFrozenInputs
                && t.PlannerCaptureProductName.Length <= 250 && !string.IsNullOrWhiteSpace(t.PlannerCaptureProductName)))
        && snapshot.Targets.Count(t => t.NextPendingProduct) <= 1
        && snapshot.Targets.Count(t => t.PlannerFrozenInputs) <= 1
        && snapshot.Targets.Count(t => t.PlannerMlsn) <= 1
        && snapshot.Targets.Count(t => t.PlannerNutrientTarget) <= 1
        && (snapshot.ScheduledNutrientDensityChoices
            ? snapshot.Targets.All(t => t.PlannerNutrientDensityProductId.HasValue)
                && snapshot.Targets.Select(t => t.PlannerNutrientDensityProductId).Distinct().Count() == snapshot.Targets.Count
            : snapshot.Targets.Count(t => t.PlannerNutrientDensityProductId.HasValue || t.PlannerNutrientAdditionProductId.HasValue
                || t.PlannerNutrientCorrectionProductId.HasValue || t.PlannerNutrientRateUnitProductId.HasValue) <= 1)
        && snapshot.Targets.Count(t => t.IrrigationSimulatorAreaId.HasValue) <= 1
        && snapshot.Targets.Count(t => t.WeatherLocationEntrance) <= 1
        && snapshot.Targets.Count(t => t.SurfaceBatchEditor) <= 1
        && snapshot.Targets.Count(t => t.OrganizationLocationMenuId.HasValue) <= 1
        && snapshot.Targets.Count(t => t.ReceiptOrderLookup) <= 1
        && snapshot.Targets.Count(t => t.RequisitionManagerLookup) <= 1
        && snapshot.Targets.Count(t => t.ProductCompositionKind is not null) <= 1
        && snapshot.Targets.Count(t => t.ProductSiteEditor) <= 1
        && snapshot.Targets.Count(t => t.PlannerLabKind is not null) <= 1
        && snapshot.Targets.Count(t => t.CatchCanActivation is not null) <= 1
        && snapshot.Targets.Count(t => t.BoundaryApproval is not null) <= 1
        && snapshot.Targets.Count(t => t.FieldApplicationCorrection) <= 1
        && snapshot.Targets.Count(t => t.FieldApplicationHistoryDay) <= 1
        && snapshot.Targets.Count(t => t.GreenSpeedHistoryFilterFieldId.HasValue) <= 1
        && snapshot.Targets.Count(t => t.PlanningHubYear.HasValue) <= 1
        && snapshot.Targets.Where(t => t.ModuleFieldAccessKey is not null).Select(t => t.ModuleFieldAccessKey).Distinct().Count()
            == snapshot.Targets.Count(t => t.ModuleFieldAccessKey is not null)
        && snapshot.Targets.Select(t => t.Id).Distinct().Count() == snapshot.Targets.Count;
}
