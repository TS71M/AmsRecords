using Lib.Utilities;
using UnitId = Lib.Enums.Units;

namespace AmsRecords.FieldMeasurements;

public static class ClippingIntervalPolicy
{
    public const int Confirmed = 1;
    public const int Estimated = 2;
    static readonly decimal TicksPerHour = TimeSpan.TicksPerSecond
        * AgronomyUnitCatalog.Convert(1m, UnitId.duration_hour, UnitId.duration_second);
    static readonly decimal MaximumHours = AgronomyUnitCatalog.Convert(365m, UnitId.duration_day, UnitId.duration_hour);

    public static decimal ElapsedHours(TimeSpan interval) => interval.Ticks / TicksPerHour;

    public static bool TryPreviousCut(DateTime measuredAt, decimal? elapsedHours, out DateTime previousCut)
    {
        previousCut = default;
        if (elapsedHours is not { } hours || hours <= 0m || hours > MaximumHours)
            return false;

        var ticks = decimal.Round(hours * TicksPerHour, 0, MidpointRounding.AwayFromZero);
        if (ticks < TimeSpan.TicksPerMicrosecond || ticks > measuredAt.Ticks)
            return false;

        previousCut = measuredAt.AddTicks(-(long)ticks);
        return true;
    }

    public sealed record Assessment(string Status, decimal? Hours, decimal? SuggestedHours, decimal? RecordingGapHours);

    public sealed record DisplayRate(decimal? Hours, decimal? DailyRate, bool IsEstimated);
    public sealed record PeriodRate(decimal? DailyRate, bool IsEstimated, int ComparableCount, int MeasurementCount);

    public static PeriodRate SummarizePeriod(IReadOnlyList<FieldMeasurementDtos.ClippingVolumeDto> measurements)
    {
        var comparable = measurements.Select(measurement => (measurement.YieldMlPerM2, Rate: ResolveDisplay(measurement)))
            .Where(point => point.YieldMlPerM2.HasValue && point.Rate.Hours > 0m).ToArray();
        var hours = comparable.Sum(point => point.Rate.Hours!.Value);
        var rate = hours <= 0m ? (decimal?)null
            : ClippingVolumeNormalization.DailyRate(comparable.Sum(point => point.YieldMlPerM2!.Value), hours);
        return new(rate, comparable.Any(point => point.Rate.IsEstimated), comparable.Length, measurements.Count);
    }

    // Derived presentation only: never turn inferred cadence into a confirmed mowing record.
    public static DisplayRate ResolveDisplay(FieldMeasurementDtos.ClippingVolumeDto measurement)
    {
        var confirmed = measurement.IntervalStatus == "Confirmed";
        decimal? hours = confirmed ? measurement.AccumulationHours
            : measurement.IntervalStatus == "Estimated" && measurement.PreviousCutAtUtc.HasValue
                ? ElapsedHours(measurement.MeasuredAtUtc - measurement.PreviousCutAtUtc.Value)
                : measurement.SuggestedIntervalHours;
        if (hours is not > 0m) return new(null, null, !confirmed);
        var rate = measurement.YieldMlPerM2.HasValue
            ? ClippingVolumeNormalization.DailyRate(measurement.YieldMlPerM2.Value, hours.Value)
            : (decimal?)null;
        return new(hours, confirmed ? measurement.YieldMlPerM2PerDay ?? rate : measurement.IntervalStatus == "Estimated" ? measurement.EstimatedDailyRate ?? rate : rate, !confirmed);
    }

    public static Assessment Assess(DateTime measuredAt, DateTime? previousCut, int? source, IReadOnlyList<DateTime> history)
    {
        var earlier = history.Where(x => x < measuredAt && (measuredAt - x).TotalDays <= 90).Distinct().OrderDescending().Take(21).ToArray();
        decimal? gap = earlier.Length == 0 ? null : ElapsedHours(measuredAt - earlier[0]);
        // Historical cadence is a suggestion, never evidence that every cut was recorded.
        var intervals = earlier.Zip(earlier.Skip(1), (recent, previous) => ElapsedHours(recent - previous)).Where(x => x > 0m).Order().ToArray();
        decimal? usual = intervals.Length < 3 ? null : intervals.Length % 2 == 0
            ? (intervals[intervals.Length / 2 - 1] + intervals[intervals.Length / 2]) / 2
            : intervals[intervals.Length / 2];
        if (previousCut.HasValue && previousCut < measuredAt && source is Confirmed or Estimated)
            return new(source == Confirmed ? "Confirmed" : "Estimated", ElapsedHours(measuredAt - previousCut.Value), usual, gap);
        return new(gap.HasValue && usual.HasValue && gap > usual * 2 ? "SuspiciousGap" : "Unknown", null, usual, gap);
    }
}
