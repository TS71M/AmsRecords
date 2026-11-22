using Lib.Utilities;
using UnitId = Lib.Enums.Units;

namespace AmsRecords.FieldMeasurements;

/// <summary>
/// Normalizes a complete clipping collection using the standard turfgrass
/// reporting unit recommended by the Asian Turfgrass Center.
/// </summary>
public static class ClippingVolumeNormalization
{
    public const string DailyRateUnit = "mL/m²/day";
    public const string StandardUnit = "mL/m²";
    public const int StoragePrecision = 3;
    static readonly decimal HoursPerDay = AgronomyUnitCatalog.Convert(1m, UnitId.duration_day, UnitId.duration_hour);

    public static decimal? CalculateMlPerM2(decimal canonicalLitres, decimal? sampleAreaM2)
    {
        if (canonicalLitres < 0m)
            throw new ArgumentOutOfRangeException(nameof(canonicalLitres));
        if (!sampleAreaM2.HasValue || sampleAreaM2.Value <= 0m)
            return null;

        return AgronomyUnitCatalog.Convert(canonicalLitres, UnitId.l, UnitId.ml) / sampleAreaM2.Value;
    }

    public static decimal? CalculateMlPerM2PerDay(
        decimal canonicalLitres,
        decimal? sampleAreaM2,
        DateTime measuredAtUtc,
        DateTime? previousMeasurementAtUtc)
    {
        var yield = CalculateMlPerM2(canonicalLitres, sampleAreaM2);
        if (!yield.HasValue || !previousMeasurementAtUtc.HasValue)
            return null;

        var elapsedHours = ClippingIntervalPolicy.ElapsedHours(measuredAtUtc - previousMeasurementAtUtc.Value);
        if (elapsedHours <= 0m)
            return null;

        return DailyRate(yield.Value, elapsedHours);
    }

    internal static decimal DailyRate(decimal totalYield, decimal elapsedHours)
        => totalYield * HoursPerDay / elapsedHours;
}
