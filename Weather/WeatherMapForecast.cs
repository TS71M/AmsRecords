using AmsRecords.Units;
using Lib.Enums;
using static AmsRecords.Weather.WeatherForecastDtos;

namespace AmsRecords.Weather;

public sealed record WeatherMapDay(
    DateOnly DateLocal, UnitValueDto Temperature, UnitValueDto Humidity, UnitValueDto DewPoint,
    string WeatherMain, decimal? ProbabilityPct, decimal? ExpectedRain, string RainUnit, string Wind,
    int HoursAvailable, decimal? TemperatureComparableValue, decimal? DewPointComparableValue);

public sealed record WeatherMapHour(
    DateTime ForecastForUtc, DateTime ForecastForLocal, DateOnly DateLocal,
    UnitValueDto Temperature, UnitValueDto Humidity, UnitValueDto DewPoint,
    string WeatherMain, decimal? ProbabilityPct, decimal? ExpectedRain, string RainUnit, string Wind,
    int HoursAvailable, decimal? TemperatureComparableValue, decimal? DewPointComparableValue);

/// <summary>One forecast projection policy for mobile and web weather maps, using the forecast's own local dates.</summary>
public static class WeatherMapForecast
{
    public static IReadOnlyList<WeatherMapDay> Build(IEnumerable<WeatherForecastMiniHourDto>? hours, DateOnly today)
        => (hours ?? []).Where(hour => hour.DateLocal >= today && hour.DateLocal <= today.AddDays(5))
            .OrderBy(hour => hour.ForecastForUtc).DistinctBy(hour => hour.ForecastForUtc)
            .GroupBy(hour => hour.DateLocal).OrderBy(group => group.Key)
            .Select(group =>
            {
                var rows = group.ToList();
                var temperature = WeatherMeasurementSeries.Read(rows.Select(row => row.Temp), UnitTypes.Temperature);
                var dew = WeatherMeasurementSeries.Read(rows.Select(row => row.DewPoint), UnitTypes.Temperature);
                var rain = WeatherMeasurementSeries.Read(rows.Select(row => row.RainMm1h), UnitTypes.Rain);
                return new WeatherMapDay(group.Key, Average(temperature), Average(WeatherMeasurementSeries.Read(rows.Select(row => row.Rh), UnitTypes.SoilPercent)), Average(dew),
                    rows.Where(row => !string.IsNullOrWhiteSpace(row.WeatherMain)).GroupBy(row => row.WeatherMain!.Trim(), StringComparer.OrdinalIgnoreCase)
                        .OrderByDescending(group => group.Count()).Select(group => group.Key).FirstOrDefault() ?? "",
                    rows.Max(row => row.Pop.Value), rain.Values.Count == 0 ? null : Math.Round(rain.Values.Sum(), WeatherMeasurementSeries.RainPrecision(rain.UnitShort)),
                    string.IsNullOrWhiteSpace(rain.UnitShort) ? "mm" : rain.UnitShort,
                    rows.FirstOrDefault(row => !string.IsNullOrWhiteSpace(row.Wind.Text))?.Wind.Text ?? "",
                    rows.Count, temperature.AverageCelsius(), dew.AverageCelsius());
            }).ToList();

    // Start at the next whole UTC hour. UTC keys keep repeated/skipped local DST
    // hours distinct; missing slots remain absent rather than borrowing observations.
    public static DateTime HourlyWindowStart(DateTime utcNow)
        => new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, utcNow.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);

    public static IReadOnlyList<WeatherMapHour> BuildHours(IEnumerable<WeatherForecastMiniHourDto>? hours, DateTime utcNow)
    {
        var start = HourlyWindowStart(utcNow);
        return (hours ?? []).Where(hour => hour.ForecastForUtc >= start && hour.ForecastForUtc < start.AddHours(24))
            .OrderBy(hour => hour.ForecastForUtc).DistinctBy(hour => hour.ForecastForUtc)
            .Select(hour => new WeatherMapHour(DateTime.SpecifyKind(hour.ForecastForUtc, DateTimeKind.Utc),
                hour.ForecastForLocal, hour.DateLocal, hour.Temp, hour.Rh, hour.DewPoint, hour.WeatherMain ?? "",
                hour.Pop.Value, hour.RainMm1h.Value, hour.RainMm1h.UnitShort, hour.Wind.Text, 1,
                WeatherMeasurementSeries.Celsius(hour.Temp), WeatherMeasurementSeries.Celsius(hour.DewPoint))).ToList();
    }

    static UnitValueDto Average(WeatherMeasurementSeries series)
    {
        if (series.Values.Count == 0) return new();
        var average = Math.Round(series.Values.Average(), 1);
        return new(average, series.Format(average), series.UnitShort);
    }
}
