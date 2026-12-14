namespace AmsRecords.FieldMeasurements;

public static class FieldMeasurementDtos
{
    public sealed record MeasurementRecordingSelectionDto(Guid? AreaPubId = null, Guid? SurfacePubId = null,
        int? Hole = null, string? AreaName = null)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public string? FallbackAreaName { get; init; }
    }
    public sealed record MeasurementRecordingAreaDto(
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName);
    // Recording choices only. No measurement values, dates or historical IDs.
    public sealed record MeasurementRecordingSetupDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("unitPubId")] Guid UnitPubId,
        [property: JsonPropertyName("areas")] IReadOnlyList<MeasurementRecordingAreaDto> Areas,
        [property: JsonPropertyName("greenSpeedSurfaces")] IReadOnlyList<GreenSpeedSurfaceDto> GreenSpeedSurfaces,
        [property: JsonPropertyName("canViewHistory")] bool CanViewHistory,
        [property: JsonPropertyName("clippingSurfaces")] IReadOnlyList<ClippingSurfaceDto>? ClippingSurfaces = null);
    public sealed record MeasurementRecordingReceiptDto(
        [property: JsonPropertyName("recordPubId")] Guid RecordPubId,
        [property: JsonPropertyName("recorded")] bool Recorded);

    public sealed record MeasurementTimelineQueryDto(
        [property: JsonPropertyName("fromUtc")] DateTime? FromUtc,
        [property: JsonPropertyName("toUtc")] DateTime? ToUtc,
        [property: JsonPropertyName("areaPubId")] Guid? AreaPubId);

    public sealed record ClippingSurfaceDto(
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("holePubId")] Guid HolePubId,
        [property: JsonPropertyName("surfaceName")] string SurfaceName,
        [property: JsonPropertyName("label")] string Label,
        [property: JsonPropertyName("surfaceAreaM2")] decimal SurfaceAreaM2 = 0m);

    public sealed record ClippingVolumeCreateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("measuredAtUtc")] DateTime MeasuredAtUtc,
        [property: JsonPropertyName("volume")] decimal Volume,
        [property: JsonPropertyName("inputUnitPubId")] Guid? InputUnitPubId = null,
        // Accepted only with explicit provenance: 0 unknown, 1 confirmed, 2 estimated.
        // Omitted provenance preserves compatibility without trusting old automatic timestamps.
        [property: JsonPropertyName("previousCutAtUtc")] DateTime? PreviousCutAtUtc = null,
        [property: JsonPropertyName("cutIntervalSource")] int? CutIntervalSource = null)
    {
        [JsonPropertyName("expectedVersion"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExpectedVersion { get; init; }
    }

    public sealed record ClippingVolumeDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("holePubId")] Guid HolePubId,
        [property: JsonPropertyName("surfaceName")] string SurfaceName,
        [property: JsonPropertyName("measuredAtUtc")] DateTime MeasuredAtUtc,
        [property: JsonPropertyName("volume")] decimal Volume,
        [property: JsonPropertyName("sampleAreaM2")] decimal? SampleAreaM2 = null,
        [property: JsonPropertyName("yieldMlPerM2")] decimal? YieldMlPerM2 = null,
        // Explicitly confirmed or estimated previous cut, not the previous recording.
        [property: JsonPropertyName("previousCutAtUtc")] DateTime? PreviousCutAtUtc = null,
        [property: JsonPropertyName("accumulationHours")] decimal? AccumulationHours = null,
        [property: JsonPropertyName("yieldMlPerM2PerDay")] decimal? YieldMlPerM2PerDay = null,
        [property: JsonPropertyName("intervalStatus")] string IntervalStatus = "Unknown",
        [property: JsonPropertyName("suggestedIntervalHours")] decimal? SuggestedIntervalHours = null,
        [property: JsonPropertyName("recordingGapHours")] decimal? RecordingGapHours = null,
        [property: JsonPropertyName("estimatedDailyRate")] decimal? EstimatedDailyRate = null)
    {
        [JsonPropertyName("fieldPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? FieldPubId { get; init; }
        [JsonPropertyName("unitPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? UnitPubId { get; init; }
        [JsonPropertyName("unit"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Unit { get; init; }
        [JsonPropertyName("version"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Version { get; init; }
        [JsonPropertyName("canonicalLitres"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? CanonicalLitres { get; init; }
    }

    public sealed record ClippingVolumeTimelineDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("clippingSurfaces")] IReadOnlyList<ClippingSurfaceDto> ClippingSurfaces,
        [property: JsonPropertyName("measurements")] IReadOnlyList<ClippingVolumeDto> Measurements,
        [property: JsonPropertyName("unitPubId")] Guid? UnitPubId = null,
        [property: JsonPropertyName("normalizedUnit")] string NormalizedUnit = "mL/m²",
        [property: JsonPropertyName("dailyRateUnit")] string DailyRateUnit = "mL/m²/day");

    public sealed record GreenSpeedSurfaceDto(
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("holePubId")] Guid HolePubId,
        [property: JsonPropertyName("surfaceName")] string SurfaceName,
        [property: JsonPropertyName("label")] string Label)
    {
        public int? HoleNumber { get; init; }

        [JsonIgnore]
        public string RecordingLabel
        {
            get
            {
                var prefix = AmsRecords.Surfaces.SurfaceLabelPolicy.FormatAreaLabel(AreaName, null, "Surface") + " · ";
                return Label?.StartsWith(prefix, StringComparison.Ordinal) == true ? Label[prefix.Length..] : SurfaceName;
            }
        }
    }

    public sealed record GreenSpeedCreateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("measuredAtUtc")] DateTime MeasuredAtUtc,
        [property: JsonPropertyName("speed")] decimal Speed,
        [property: JsonPropertyName("inputUnitPubId")] Guid? InputUnitPubId = null)
    {
        [JsonPropertyName("expectedVersion"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExpectedVersion { get; init; }
    }

    public sealed record GreenSpeedDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("surfacePubId")] Guid SurfacePubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("holePubId")] Guid HolePubId,
        [property: JsonPropertyName("surfaceName")] string SurfaceName,
        [property: JsonPropertyName("measuredAtUtc")] DateTime MeasuredAtUtc,
        [property: JsonPropertyName("speed")] decimal Speed)
    {
        [JsonPropertyName("version"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Version { get; init; }
        [JsonPropertyName("fieldPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? FieldPubId { get; init; }
        [JsonPropertyName("unitPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? UnitPubId { get; init; }
        [JsonPropertyName("unit"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Unit { get; init; }
        [JsonPropertyName("reviewLocation"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ReviewLocation { get; init; }
        [JsonPropertyName("canonicalMetres"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? CanonicalMetres { get; init; }
    }

    public sealed record GreenSpeedTimelineDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("greenSpeedSurfaces")] IReadOnlyList<GreenSpeedSurfaceDto> GreenSpeedSurfaces,
        [property: JsonPropertyName("measurements")] IReadOnlyList<GreenSpeedDto> Measurements,
        [property: JsonPropertyName("unitPubId")] Guid? UnitPubId = null)
    {
        [JsonPropertyName("historyTruncated"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool HistoryTruncated { get; init; }
    }

    public sealed record CuttingHeightCreateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("measuredOn")] DateTime MeasuredOn,
        [property: JsonPropertyName("height")] decimal Height,
        [property: JsonPropertyName("inputUnitPubId")] Guid? InputUnitPubId = null,
        [property: JsonPropertyName("utcOffsetMinutes")] int? UtcOffsetMinutes = null)
    {
        [JsonPropertyName("expectedVersion"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExpectedVersion { get; init; }
    }

    public sealed record CuttingHeightDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("measuredOn")] DateTime MeasuredOn,
        [property: JsonPropertyName("height")] decimal Height)
    {
        [JsonPropertyName("version"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Version { get; init; }
        [JsonPropertyName("fieldPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? FieldPubId { get; init; }
        [JsonPropertyName("unitPubId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? UnitPubId { get; init; }
        [JsonPropertyName("unit"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Unit { get; init; }
        [JsonPropertyName("canonicalMetres"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? CanonicalMetres { get; init; }
    }

    public sealed record CuttingHeightTimelineDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("measurements")] IReadOnlyList<CuttingHeightDto> Measurements,
        [property: JsonPropertyName("unitPubId")] Guid? UnitPubId = null);

    public sealed record CuttingHeightAreaLatestDto(
        [property: JsonPropertyName("areaPubId")] Guid AreaPubId,
        [property: JsonPropertyName("areaName")] string AreaName,
        [property: JsonPropertyName("measurementPubId")] Guid? MeasurementPubId,
        [property: JsonPropertyName("measuredOn")] DateTime? MeasuredOn,
        [property: JsonPropertyName("height")] decimal? Height);

    public sealed record CuttingHeightLatestByAreaDto(
        [property: JsonPropertyName("fieldPubId")] Guid FieldPubId,
        [property: JsonPropertyName("fieldName")] string FieldName,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("areas")] IReadOnlyList<CuttingHeightAreaLatestDto> Areas,
        [property: JsonPropertyName("unitPubId")] Guid? UnitPubId = null);
}
