using static AmsRecords.Weather.WeatherCurrentDtos;
using static AmsRecords.Weather.WeatherForecastDtos;
using PhysicalUnits = Lib.Enums.Units;

namespace AmsRecords.Weather;

public sealed record WeatherForecastDayDisplay(DateOnly Date, IReadOnlyList<WeatherForecastHourDisplayDto> Hours,
    decimal? LowTemperature, decimal? HighTemperature, decimal? RainTotal, decimal? PeakWind);

public sealed record WeatherForecastDisplay(IReadOnlyList<WeatherForecastDayDisplay> Days, string TemperatureUnit,
    string RainUnit, string WindUnit)
{
    public static WeatherForecastDisplay Project(IEnumerable<WeatherForecastHourDisplayDto> forecast, WeatherCurrentDto? current = null)
    {
        var days = forecast.OrderBy(hour => hour.ForecastForUtc).Take(120).GroupBy(hour => hour.DateLocal).Take(5).ToArray();
        var all = days.SelectMany(day => day).ToArray();
        var temperature = WeatherMeasurementSeries.DisplaySymbol(all.Select(hour => hour.Temp), PhysicalUnits.celsius, current?.Temp?.UnitShort);
        var rain = WeatherMeasurementSeries.DisplaySymbol(all.Select(hour => hour.RainMm1h), PhysicalUnits.rain_mm, current?.RainMm1h?.UnitShort);
        var wind = WeatherMeasurementSeries.DisplaySymbol(all.Select(hour => hour.Wind), PhysicalUnits.metres_per_second, current?.WindSpeedMs?.UnitShort);
        return new(days.Select(ProjectDay).ToArray(), temperature, rain, wind);

        WeatherForecastDayDisplay ProjectDay(IGrouping<DateOnly, WeatherForecastHourDisplayDto> day)
        {
            var rainPrecision = WeatherMeasurementSeries.RainPrecision(rain);
            var hours = day.Select(hour => hour with
            {
                Temp = WeatherMeasurementSeries.ProjectValue(hour.Temp, PhysicalUnits.celsius, temperature, 1) ?? new(),
                RainMm1h = WeatherMeasurementSeries.ProjectValue(hour.RainMm1h, PhysicalUnits.rain_mm, rain, rainPrecision) ?? new(),
                Wind = WeatherMeasurementSeries.ProjectValue(hour.Wind, PhysicalUnits.metres_per_second, wind, 1) ?? new()
            }).ToArray();
            var temperatures = hours.Select(hour => hour.Temp.Value).ToArray();
            var rainfall = hours.Select(hour => hour.RainMm1h.Value).OfType<decimal>().ToArray();
            return new(day.Key, hours, temperatures.Min(), temperatures.Max(),
                rainfall.Length == 0 ? null : rainfall.Sum(), hours.Max(hour => hour.Wind.Value));
        }
    }
}
