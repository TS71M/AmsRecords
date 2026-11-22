using Lib.Utilities;
using UnitId = Lib.Enums.Units;

namespace AmsRecords.Irrigation;

public static class IrrigationVisualSimulatorDtos
{
    static readonly AgronomyUnitDefinition Minute = AgronomyUnitCatalog.Get(UnitId.duration_minute);
    static readonly AgronomyUnitDefinition Second = AgronomyUnitCatalog.Get(UnitId.duration_second);

    public static double RuntimeInSeconds(double minutes)
        => UnitScale.Convert(minutes, (double)Minute.Factor, (double)Minute.Offset, (double)Second.Factor, (double)Second.Offset);

    public sealed record IrrigationSimulatorNozzleSourceDto(Guid PubId, string Label);
    public sealed record IrrigationNozzleComparisonDto(int Position, string Label, string Recorded, string Recommended, bool Matches);
    public sealed record IrrigationSimulatorPortDto(string Key, Guid ComponentPubId, string State = "installed");
    public sealed record IrrigationSimulatorMeasuredProfileDto(Guid SetPubId,
        IReadOnlyList<IrrigationSimulatorPortDto> Ports, decimal PressureBar, decimal ArcDegrees,
        decimal FlowM3H, decimal RadiusM, string Source,
        IReadOnlyList<SprinklerPerformanceDtos.SprinklerDistributionPointSaveDto> Points);
    public sealed record IrrigationSimulatorComponentDto(Guid PubId, string PartNumber, string Name, string Color);
    public sealed record IrrigationSimulatorSetPortDto(string Key, string Label, Guid ComponentPubId);
    public sealed record IrrigationSimulatorSetDto(Guid PubId, string Name, string Generation,
        DateOnly? ValidFrom, DateOnly? ValidUntil, int SourcePage,
        IReadOnlyList<IrrigationSimulatorSetPortDto> Ports, IReadOnlyList<decimal>? Trajectories = null);
    public sealed record IrrigationSimulatorModelCatalogDto(Guid ModelPubId,
        IReadOnlyList<IrrigationSimulatorSetDto> Sets, IReadOnlyList<IrrigationSimulatorComponentDto> Components);
    public sealed record IrrigationSimulatorPlaybackHeadDto(Guid HeadPubId, double RuntimeSeconds,
        IReadOnlyList<int> CellIndices, IReadOnlyList<double> DepthMm, double? UniformReferenceDepthMm = null);
    public sealed record IrrigationSimulatorViewDto(IrrigationSimulatorGridDto Grid,
        IReadOnlyList<IrrigationSimulatorHeadResultDto> Heads,
        IReadOnlyList<IrrigationSimulatorPlaybackHeadDto> PlaybackHeads,
        IReadOnlyList<string> Warnings, bool Complete, IrrigationDistributionMetrics? Metrics = null);
    public sealed record IrrigationSimulatorAreaOptionDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("hasBoundary")] bool HasBoundary,
        Guid? SurfacePubId = null);

    public sealed record IrrigationSimulatorNozzleOptionDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("nominalPressureBar")] decimal? NominalPressureBar,
        [property: JsonPropertyName("minimumPressureBar")] decimal MinimumPressureBar,
        [property: JsonPropertyName("maximumPressureBar")] decimal MaximumPressureBar);

    public sealed record IrrigationSimulatorHeadDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("stationName")] string StationName,
        [property: JsonPropertyName("controllerName")] string ControllerName,
        [property: JsonPropertyName("modelName")] string ModelName,
        [property: JsonPropertyName("installedNozzlePubId")] Guid? InstalledNozzlePubId,
        [property: JsonPropertyName("installedNozzleName")] string InstalledNozzleName,
        [property: JsonPropertyName("installedPressureBar")] decimal? InstalledPressureBar,
        [property: JsonPropertyName("mapX")] double? MapX,
        [property: JsonPropertyName("mapY")] double? MapY,
        [property: JsonPropertyName("arcDegrees")] decimal ArcDegrees,
        [property: JsonPropertyName("orientationDegrees")] decimal OrientationDegrees,
        [property: JsonPropertyName("isAreaMember")] bool IsAreaMember,
        [property: JsonPropertyName("nozzles")] IReadOnlyList<IrrigationSimulatorNozzleOptionDto> Nozzles,
        [property: JsonPropertyName("limitation")] string? Limitation,
        [property: JsonPropertyName("modelPubId")] Guid? ModelPubId = null,
        Guid? RecordedSetPubId = null,
        Guid? RecommendedSetPubId = null,
        IReadOnlyList<IrrigationNozzleComparisonDto>? NozzleComparison = null,
        bool PressureAssumed = false, bool ArcAssumed = false,
        IReadOnlyList<IrrigationSimulatorNozzleSourceDto>? RearSources = null);

    public sealed record IrrigationSimulatorWorkspaceDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("systemName")] string SystemName,
        [property: JsonPropertyName("areas")] IReadOnlyList<IrrigationSimulatorAreaOptionDto> Areas,
        [property: JsonPropertyName("boundary")] IrrigationDigitalTwinDtos.IrrigationAreaBoundaryDto Boundary,
        [property: JsonPropertyName("heads")] IReadOnlyList<IrrigationSimulatorHeadDto> Heads,
        [property: JsonPropertyName("defaultRuntimeMinutes")] double DefaultRuntimeMinutes,
        [property: JsonPropertyName("defaultTargetDepthMm")] double DefaultTargetDepthMm,
        [property: JsonPropertyName("defaultGridResolutionM")] double DefaultGridResolutionM,
        [property: JsonPropertyName("targetToleranceFraction")] double TargetToleranceFraction,
        [property: JsonPropertyName("warnings")] IReadOnlyList<string> Warnings,
        [property: JsonPropertyName("calibration")] CatchCanCalibrationDtos.IrrigationModelCalibrationSummaryDto? Calibration = null,
        [property: JsonPropertyName("configurationCatalog")] IReadOnlyList<IrrigationSimulatorModelCatalogDto>? ConfigurationCatalog = null,
        Guid? SurfacePubId = null,
        bool UsesRecordedSprinklers = false,
        IrrigationBoundaryMapDto? RecordingMap = null);

    public sealed record IrrigationSimulatorHeadOverrideDto(
        [property: JsonPropertyName("headPubId")] Guid HeadPubId,
        [property: JsonPropertyName("enabled")] bool Enabled,
        [property: JsonPropertyName("runtimeMinutes")] double? RuntimeMinutes,
        [property: JsonPropertyName("nozzlePubId")] Guid? NozzlePubId,
        [property: JsonPropertyName("pressureBar")] decimal? PressureBar,
        [property: JsonPropertyName("arcDegrees")] decimal? ArcDegrees = null,
        [property: JsonPropertyName("setPubId")] Guid? SetPubId = null,
        [property: JsonPropertyName("ports")] IReadOnlyList<IrrigationSimulatorPortDto>? Ports = null,
        [property: JsonPropertyName("measuredProfile")] IrrigationSimulatorMeasuredProfileDto? MeasuredProfile = null,
        decimal? BearingDegrees = null, decimal? TrajectoryDegrees = null, Guid? RearSourceDocumentPubId = null);

    public sealed record IrrigationSimulatorRequestDto(
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("runtimeMinutes")] double RuntimeMinutes,
        [property: JsonPropertyName("targetDepthMm")] double TargetDepthMm,
        [property: JsonPropertyName("gridResolutionM")] double GridResolutionM,
        [property: JsonPropertyName("includeInstalledComparison")] bool IncludeInstalledComparison,
        [property: JsonPropertyName("headOverrides")] IReadOnlyList<IrrigationSimulatorHeadOverrideDto> HeadOverrides,
        [property: JsonPropertyName("applySiteCalibration")] bool? ApplySiteCalibration = null,
        [property: JsonPropertyName("includePlayback")] bool IncludePlayback = false);

    public sealed record IrrigationSimulatorSprayJetDto(string Role, double RadiusM, double OffsetDegrees);
    public sealed record IrrigationSimulatorHeadResultDto(
        [property: JsonPropertyName("headPubId")] Guid HeadPubId,
        [property: JsonPropertyName("enabled")] bool Enabled,
        [property: JsonPropertyName("runtimeMinutes")] double RuntimeMinutes,
        [property: JsonPropertyName("nozzlePubId")] Guid? NozzlePubId,
        [property: JsonPropertyName("nozzleName")] string NozzleName,
        [property: JsonPropertyName("pressureBar")] decimal? PressureBar,
        [property: JsonPropertyName("flowM3H")] double? FlowM3H,
        [property: JsonPropertyName("radiusM")] double? RadiusM,
        [property: JsonPropertyName("arcDegrees")] decimal ArcDegrees,
        [property: JsonPropertyName("performanceStatus")] string PerformanceStatus,
        [property: JsonPropertyName("simulated")] bool Simulated,
        [property: JsonPropertyName("limitation")] string? Limitation,
        [property: JsonPropertyName("rotationSeconds")] decimal? RotationSeconds = null,
        [property: JsonPropertyName("setPubId")] Guid? SetPubId = null,
        [property: JsonPropertyName("evidenceBasis")] string? EvidenceBasis = null,
        decimal? OrientationDegrees = null, IReadOnlyList<IrrigationSimulatorSprayJetDto>? SprayJets = null, double? ApplicationAreaM2 = null)
    {
        [JsonPropertyName("runtimeSeconds")] public double RuntimeSeconds => RuntimeInSeconds(RuntimeMinutes);
    }

    public sealed record IrrigationSimulatorGridDto(
        [property: JsonPropertyName("originX")] double OriginX,
        [property: JsonPropertyName("originY")] double OriginY,
        [property: JsonPropertyName("cellSizeM")] double CellSizeM,
        [property: JsonPropertyName("width")] int Width,
        [property: JsonPropertyName("height")] int Height,
        [property: JsonPropertyName("applicationDepthMm")] IReadOnlyList<double> ApplicationDepthMm,
        [property: JsonPropertyName("targetMask")] IReadOnlyList<bool> TargetMask);

    public sealed record IrrigationSimulatorResultDto(
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("grid")] IrrigationSimulatorGridDto Grid,
        [property: JsonPropertyName("heads")] IReadOnlyList<IrrigationSimulatorHeadResultDto> Heads,
        [property: JsonPropertyName("metrics")] IrrigationDistributionMetrics Metrics,
        [property: JsonPropertyName("installedMetrics")] IrrigationDistributionMetrics? InstalledMetrics,
        [property: JsonPropertyName("comparison")] IrrigationDistributionComparison? Comparison,
        [property: JsonPropertyName("confidence")] IrrigationSimulationConfidence Confidence,
        [property: JsonPropertyName("warnings")] IReadOnlyList<string> Warnings,
        [property: JsonPropertyName("calibration")] CatchCanCalibrationDtos.IrrigationModelCalibrationSummaryDto? Calibration = null,
        [property: JsonPropertyName("playbackHeads")] IReadOnlyList<IrrigationSimulatorPlaybackHeadDto>? PlaybackHeads = null,
        [property: JsonPropertyName("installedView")] IrrigationSimulatorViewDto? InstalledView = null,
        [property: JsonPropertyName("complete")] bool Complete = true,
        [property: JsonPropertyName("referenceView")] IrrigationSimulatorViewDto? ReferenceView = null);
}
