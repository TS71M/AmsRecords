using System.Globalization;
using AmsRecords.Units;
using Lib.Enums;
using Lib.Utilities;
using PhysicalUnits = Lib.Enums.Units;

namespace AmsRecords.Weather;

/// <summary>Combines forecast values in one observed or explicitly requested unit.</summary>
public sealed record WeatherMeasurementSeries(IReadOnlyList<decimal> Values, string UnitShort)
{
    public static WeatherMeasurementSeries Read(IEnumerable<UnitValueDto?> measurements, UnitTypes type, string? targetUnit = null)
    {
        var available = measurements.Where(value => value?.Value is not null).OfType<UnitValueDto>().ToList();
        var symbol = targetUnit ?? (available.Count > 0 ? available[0].UnitShort : string.Empty);
        var target = AgronomyUnitCatalog.Find(symbol, type);
        var values = new List<decimal>(available.Count);
        foreach (var measurement in available)
        {
            var amount = measurement.Value!.Value;
            if (string.Equals(measurement.UnitShort, symbol, StringComparison.OrdinalIgnoreCase))
            {
                values.Add(amount);
                continue;
            }

            var source = AgronomyUnitCatalog.Find(measurement.UnitShort, type);
            if (source is null || target is null)
                return new([], symbol);

            values.Add(AgronomyUnitCatalog.Convert(amount, source.Id, target.Id));
        }

        return new(values, symbol);
    }

    public static decimal? Celsius(UnitValueDto? value)
        => value?.Value is { } amount && AgronomyUnitCatalog.Find(value.UnitShort, UnitTypes.Temperature) is { } unit
            ? Math.Round(AgronomyUnitCatalog.Convert(amount, unit.Id, PhysicalUnits.celsius), 12) : null;

    public decimal? AverageCelsius()
        => Values.Count == 0 ? null : Celsius(new UnitValueDto(Values.Average(), "", UnitShort));

    public static decimal? FromCanonical(decimal value, UnitTypes type, string symbol)
        => AgronomyUnitCatalog.Find(symbol, type) is { } target
            ? UnitScale.FromBase(value, target.Factor, target.Offset) : null;

    public static int RainPrecision(string? symbol)
        => AgronomyUnitCatalog.Find(symbol, UnitTypes.Rain)?.Id is PhysicalUnits.rain_inch or PhysicalUnits.rain_cm ? 2 : 1;

    public string Format(decimal amount, int precision = 1) => Format(amount, UnitShort, precision);

    public static string Format(decimal amount, string symbol, int precision = 1)
        => $"{amount.ToString("0." + new string('#', precision), CultureInfo.CurrentCulture)} {symbol}".TrimEnd();
}
