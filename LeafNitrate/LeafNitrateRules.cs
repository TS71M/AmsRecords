using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;
using static AmsRecords.LeafNitrate.LeafNitrateDtos;

namespace AmsRecords.LeafNitrate;

/// <summary>
/// Shared, deterministic rules for the HORIBA LAQUAtwin NO3-11 measurement basis.
/// Raw readings remain unchanged; this helper only produces the comparable NO3-N value.
/// </summary>
public static class LeafNitrateRules
{
    public static LeafNitrateThresholdDto? ResolveThreshold(LeafNitrateMeasurementDto measurement,
        IReadOnlyList<LeafNitrateThresholdDto> thresholds)
    {
        var candidates = thresholds
            .Where(x => x.EffectiveFromUtc <= measurement.SampledAtUtc &&
                        (!x.EffectiveToUtc.HasValue || measurement.SampledAtUtc < x.EffectiveToUtc.Value))
            .Where(x => string.Equals(x.SampleMethod, measurement.SampleMethod, StringComparison.OrdinalIgnoreCase))
            .Where(x => AppliesToMonth(x, measurement.SampledAtUtc.Month));

        if (measurement.SurfacePubId.HasValue)
        {
            var surface = SelectMostSpecificSeason(candidates.Where(x =>
                x.ScopeType == ThresholdScopes.Surface && x.SurfacePubId == measurement.SurfacePubId));
            if (surface is not null) return surface;
        }

        return SelectMostSpecificSeason(candidates.Where(x =>
            x.ScopeType == ThresholdScopes.Area && x.AreaPubId == measurement.AreaPubId));
    }

    static LeafNitrateThresholdDto? SelectMostSpecificSeason(IEnumerable<LeafNitrateThresholdDto> candidates)
        => candidates.OrderBy(MonthSpan).ThenByDescending(x => x.EffectiveFromUtc)
            .ThenByDescending(x => x.CreatedAtUtc).FirstOrDefault();

    static int MonthSpan(LeafNitrateThresholdDto threshold)
    {
        var start = threshold.StartMonth ?? 1;
        var end = threshold.EndMonth ?? 12;
        return start <= end ? end - start + 1 : 12 - start + 1 + end;
    }

    static bool AppliesToMonth(LeafNitrateThresholdDto threshold, int month)
    {
        var start = threshold.StartMonth ?? 1;
        var end = threshold.EndMonth ?? 12;
        return start <= end ? month >= start && month <= end : month >= start || month <= end;
    }

    public static bool CanReviewRawCorrection(LeafNitrateMeasurementDto measurement)
        => measurement.Readings is { Count: 1 or 2 } readings
            && IsSupportedBasis(readings[0].RawBasis) && IsSupportedUnit(readings[0].RawUnit)
            && readings.All(r => r.RawBasis == readings[0].RawBasis && r.RawUnit == readings[0].RawUnit);

    public static LeafNitrateMeasurementCreateDto? PrepareRawCorrection(
        LeafNitrateMeasurementDto measurement, IReadOnlyList<decimal> values, string? notes)
    {
        if (!CanReviewRawCorrection(measurement) || string.IsNullOrWhiteSpace(measurement.Version)
            || values.Count != measurement.Readings.Count || notes?.Length > 1000
            || values.Any(value => !IsWithinMeterRange(value, measurement.Readings[0].RawBasis))) return null;
        return new(measurement.PubId, measurement.FieldPubId, measurement.AreaPubId, measurement.SurfacePubId,
            measurement.SampledAtUtc, measurement.Source, measurement.DeviceModel, measurement.SampleMethod,
            measurement.SampleCondition, measurement.RecentlyIrrigated, measurement.RecentlyRained, measurement.DewRemoved,
            measurement.CalibrationAtUtc, measurement.CalibrationLowPpmNo3, measurement.CalibrationHighPpmNo3,
            measurement.SampleTemperatureC, notes, measurement.Readings.OrderBy(reading => reading.Sequence).Select((reading, index) =>
                new LeafNitrateReadingInputDto(values[index], reading.RawBasis, reading.RawUnit, reading.Stabilized,
                    reading.Rejected, reading.RejectionReason)).ToArray()) { ExpectedVersion = measurement.Version };
    }

    public const decimal No3ToNo3NFactor = 14m / 62m;
    public const decimal MinimumNo3Ppm = 6m;
    public const decimal MaximumNo3Ppm = 9900m;
    public const decimal MinimumNo3NPpm = 1.4m;
    public const decimal MaximumNo3NPpm = 2200m;
    public const decimal MeterUncertaintyPercent = 10m;
    public const decimal MinimumOperatingTemperatureC = 5m;
    public const decimal MaximumOperatingTemperatureC = 40m;
    public const int SampleTemperaturePrecision = 2;

    public static CatalogUnit TemperatureDisplayUnit(CatalogUnit? unit)
        => AgronomyConverterCatalog.TemperatureScales.FirstOrDefault(scale => scale.Id == unit)?.Id ?? CatalogUnit.celsius;

    public static decimal? TemperatureForDisplay(decimal? celsius, CatalogUnit unit)
        => celsius is decimal value ? decimal.Round(AgronomyUnitCatalog.Convert(value, CatalogUnit.celsius, unit), 12) : null;

    public static string FormatTemperature(decimal? celsius, CatalogUnit unit)
        => TemperatureForDisplay(celsius, unit) is decimal value
            ? $"{value:0.##} {AgronomyUnitCatalog.Get(unit).DisplaySymbol}"
            : "—";

    public static string FormatOperatingTemperatureRange(CatalogUnit unit)
        => $"{TemperatureForDisplay(MinimumOperatingTemperatureC, unit):0.##}–{FormatTemperature(MaximumOperatingTemperatureC, unit)}";

    public static bool IsOutsideOperatingTemperature(decimal? celsius)
        // Suppress decimal residuals at the endpoints from the catalogue's repeating conversion factors.
        => celsius is decimal value && decimal.Round(value, 12) is < MinimumOperatingTemperatureC or > MaximumOperatingTemperatureC;

    public static bool IsOutsideSampleTemperature(decimal? celsius)
        => celsius is decimal value && decimal.Round(value, 12) is < -20m or > 80m;

    public static decimal? StoredTemperature(decimal? celsius)
        => celsius is decimal value ? decimal.Round(value, SampleTemperaturePrecision, MidpointRounding.AwayFromZero) : null;

    public const decimal DefaultCalibrationLowPpmNo3 = 150m;
    public const decimal DefaultCalibrationHighPpmNo3 = 2000m;
    public const int CalibrationMeasurementInterval = 30;
    public const int CalibrationRecommendedAfterDays = 3;
    public const int CalibrationOverdueAfterDays = 5;

    public sealed record CalibrationStatus(
        DateTime? LastCalibrationAtUtc,
        int MeasurementsSinceCalibration,
        int? DaysSinceCalibration,
        bool IsRecommended,
        bool IsOverdue);

    public static CalibrationStatus ResolveCalibrationStatus(
        IEnumerable<LeafNitrateMeasurementDto> measurements,
        DateTime nowUtc)
        => ResolveCalibrationStatus(measurements.Select(x => (x.SampledAtUtc, x.CalibrationAtUtc)), nowUtc);

    public static CalibrationStatus ResolveCalibrationStatus(
        IEnumerable<(DateTime SampledAtUtc, DateTime? CalibrationAtUtc)> measurements,
        DateTime nowUtc)
    {
        var items = measurements.OrderBy(x => x.SampledAtUtc).ToList();
        var lastCalibrationAtUtc = items
            .Where(x => x.CalibrationAtUtc.HasValue)
            .Select(x => x.CalibrationAtUtc!.Value)
            .OrderByDescending(x => x)
            .FirstOrDefault();

        if (lastCalibrationAtUtc == default)
            return new(null, items.Count, null, true, true);

        var normalizedNow = nowUtc.Kind == DateTimeKind.Utc ? nowUtc : nowUtc.ToUniversalTime();
        var elapsed = normalizedNow - lastCalibrationAtUtc;
        var days = Math.Max(0, (int)Math.Floor(elapsed.TotalDays));
        var count = items.Count(x => x.SampledAtUtc > lastCalibrationAtUtc);
        return new(
            lastCalibrationAtUtc,
            count,
            days,
            count >= CalibrationMeasurementInterval || elapsed >= TimeSpan.FromDays(CalibrationRecommendedAfterDays),
            elapsed >= TimeSpan.FromDays(CalibrationOverdueAfterDays));
    }

    public static decimal NormalizeToNo3NPpm(decimal rawValue, string rawBasis)
    {
        if (IsNo3Basis(rawBasis))
            return decimal.Round(rawValue * No3ToNo3NFactor, 2);
        if (IsNo3NBasis(rawBasis))
            return decimal.Round(rawValue, 2);

        throw new ArgumentException("Unsupported nitrate measurement basis.", nameof(rawBasis));
    }

    public static bool IsSupportedBasis(string? rawBasis)
        => IsNo3Basis(rawBasis) || IsNo3NBasis(rawBasis);

    public static bool IsSupportedUnit(string? rawUnit)
        => string.Equals(rawUnit?.Trim(), MeasurementUnits.Ppm, StringComparison.OrdinalIgnoreCase) ||
           string.Equals(rawUnit?.Trim(), MeasurementUnits.MgPerL, StringComparison.OrdinalIgnoreCase);

    public static bool IsWithinMeterRange(decimal rawValue, string rawBasis)
        => IsNo3Basis(rawBasis)
            ? rawValue is >= MinimumNo3Ppm and <= MaximumNo3Ppm
            : IsNo3NBasis(rawBasis) && rawValue is >= MinimumNo3NPpm and <= MaximumNo3NPpm;

    public static string NormalizeBasis(string rawBasis)
        => IsNo3NBasis(rawBasis) ? MeasurementBases.No3N : MeasurementBases.No3;

    public static string NormalizeUnit(string rawUnit)
        => string.Equals(rawUnit?.Trim(), MeasurementUnits.MgPerL, StringComparison.OrdinalIgnoreCase)
            ? MeasurementUnits.MgPerL
            : MeasurementUnits.Ppm;

    static bool IsNo3Basis(string? rawBasis)
        => string.Equals(rawBasis?.Trim(), MeasurementBases.No3, StringComparison.OrdinalIgnoreCase);

    static bool IsNo3NBasis(string? rawBasis)
        => string.Equals(rawBasis?.Trim(), MeasurementBases.No3N, StringComparison.OrdinalIgnoreCase);
}
