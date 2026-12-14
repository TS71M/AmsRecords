namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerAreaNutrientReviewDto(Guid ZonePubId, DateTime? EvidenceCapturedAtUtc, int? IncludedSurfaceCount,
    IReadOnlyList<PlannerAreaSoilAverageDto> SoilAverages, PlannerAreaUptakeDto? Uptake,
    IReadOnlyDictionary<Guid, bool>? ClippingsRemovedByArea = null);

public sealed record PlannerAreaSoilAverageDto(string Name, string? Method, string Unit,
    decimal Average, decimal SampleMinimum, decimal SampleMaximum, int SurfaceCount, DateOnly FirstSample, DateOnly LastSample,
    IReadOnlyList<PlannerAreaSoilGuidelineDto> Guidelines, int GuidelineSurfaceCount, int OutsideGuidelineCount,
    string? NutrientCode = null, Guid? AnalytePubId = null,
    AmsRecords.SoilTests.SoilTestDtos.SoilTimelineThresholdDto? Threshold = null);

public sealed record PlannerAreaSoilGuidelineDto(string? Standard, string? Version, int? OwnerType, int? OverrideOwnerType,
    decimal? Minimum, decimal? Optimum, decimal? Maximum);

public sealed record PlannerAreaUptakeDto(string Model, decimal MaximumNitrogenGramsPerM2PerMonth,
    IReadOnlyList<PlannerSeasonAreaNutrientDto> Nutrients,
    IReadOnlyList<PlannerAreaClippingRemovalDto>? ClippingRemovalByArea = null);

public sealed record PlannerAreaClippingRemovalDto(Guid AreaPubId, string AreaName,
    IReadOnlyList<PlannerClippingRemovalRangeDto> Ranges);

public sealed record PlannerClippingRemovalRangeDto(string Code, decimal MinimumGramsPerM2, decimal MaximumGramsPerM2);
