using static AmsRecords.Irrigation.HydraulicNetworkDtos;

namespace AmsRecords.Irrigation;

// Each quantity may be supplied in the canonical field or as a labelled measurement.
// Keep transport values separate from the canonical inputs consumed by the solver.
public sealed record HydraulicCalculationRequestDto(
    IReadOnlyList<HydraulicCalculationNodeDto>? Nodes,
    IReadOnlyList<HydraulicCalculationPipeDto>? Pipes,
    IReadOnlyList<HydraulicCalculationSourceDto>? Sources,
    string CalculationMethodCode = HydraulicCalculationMethods.DarcyWeisbach,
    HydraulicCalculationSettingsDto? Settings = null);

public sealed record HydraulicCalculationNodeDto(
    string Code, string NodeTypeCode, double? ElevationM = null, bool Active = true,
    string? Name = null, Guid? HeadPubId = null, HydraulicCalculationHeadDto? HeadDemand = null,
    HydraulicMeasurementDto? Elevation = null);

public sealed record HydraulicCalculationHeadDto(
    double? ReferencePressureBar = null, double? ReferenceFlowM3H = null, double? TargetPressureBar = null,
    bool Operating = true, HydraulicMeasurementDto? ReferencePressure = null,
    HydraulicMeasurementDto? ReferenceFlow = null, HydraulicMeasurementDto? TargetPressure = null);

public sealed record HydraulicCalculationPipeDto(
    string Code, string StartNodeCode, string EndNodeCode, double? LengthM = null,
    double? InternalDiameterMm = null, double? AbsoluteRoughnessMm = null, string? MaterialCode = null,
    bool Active = true, HydraulicMeasurementDto? Length = null, HydraulicMeasurementDto? InternalDiameter = null,
    HydraulicMeasurementDto? AbsoluteRoughness = null);

public sealed record HydraulicCalculationSourceDto(
    string NodeCode, double? AvailablePressureBar = null, HydraulicMeasurementDto? AvailablePressure = null);

public sealed record HydraulicCalculationSettingsDto(
    double? DesignPressureBar = null, double? VelocityWarningThresholdMS = null,
    double? PressureToleranceBar = null, double? FlowToleranceM3H = null, int? MaximumIterations = null,
    double? RelaxationFactor = null, double? WaterDensityKgM3 = null, double? KinematicViscosityM2S = null,
    HydraulicMeasurementDto? DesignPressure = null, HydraulicMeasurementDto? VelocityWarningThreshold = null,
    HydraulicMeasurementDto? PressureTolerance = null, HydraulicMeasurementDto? FlowTolerance = null,
    HydraulicMeasurementDto? WaterDensity = null, HydraulicMeasurementDto? KinematicViscosity = null);
