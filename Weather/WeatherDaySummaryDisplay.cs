using static AmsRecords.Weather.WeatherDaySummaryDtos;
using PhysicalUnits = Lib.Enums.Units;

namespace AmsRecords.Weather;

public sealed record WeatherDaySummaryDisplay(IReadOnlyList<WeatherDaySummaryDto> Rows, string TemperatureUnit, string RainUnit)
{
    public static WeatherDaySummaryDisplay Project(IReadOnlyList<WeatherDaySummaryDto> rows)
    {
        var temperature = WeatherMeasurementSeries.DisplaySymbol(rows.SelectMany(row => new[] { row.TempMean, row.TempMin, row.TempMax }),
            PhysicalUnits.celsius);
        var rain = WeatherMeasurementSeries.DisplaySymbol(rows.Select(row => row.Precip), PhysicalUnits.rain_mm);
        var rainPrecision = WeatherMeasurementSeries.RainPrecision(rain);
        return new(rows.Select(row => row with
        {
            TempMin = WeatherMeasurementSeries.ProjectValue(row.TempMin, PhysicalUnits.celsius, temperature, 1, row.TempMinC),
            TempMean = WeatherMeasurementSeries.ProjectValue(row.TempMean, PhysicalUnits.celsius, temperature, 1, row.TempMeanC),
            TempMax = WeatherMeasurementSeries.ProjectValue(row.TempMax, PhysicalUnits.celsius, temperature, 1, row.TempMaxC),
            Precip = WeatherMeasurementSeries.ProjectValue(row.Precip, PhysicalUnits.rain_mm, rain, rainPrecision, row.PrecipMm)
        }).ToArray(), temperature, rain);
    }

}
