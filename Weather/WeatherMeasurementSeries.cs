using System.Globalization;
using AmsRecords.Units;
using Lib.Enums;
using Lib.Utilities;
using PhysicalUnits = Lib.Enums.Units;

namespace AmsRecords.Weather;

/// <summary>Combines forecast values in one observed or explicitly requested unit.</summary>
public sealed record WeatherMeasurementSeries(IReadOnlyList<decimal> Values, string UnitShort)
{
    public static string DisplaySymbol(IEnumerable<UnitValueDto?> values, PhysicalUnits canonical, string? preferred = null)
    {
        var type = AgronomyUnitCatalog.Get(canonical).Type;
        if (AgronomyUnitCatalog.Find(preferred, type) is { } preference) return preference.DisplaySymbol;
        var symbols = values.Where(value => value?.Value is not null && !string.IsNullOrWhiteSpace(value.UnitShort))
            .Select(value => value!.UnitShort).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var standard = symbols.Select(symbol => AgronomyUnitCatalog.Find(symbol, type)).FirstOrDefault(unit => unit is not null);
        // A consistently reported custom unit can still be displayed without guessing its scale.
        return standard?.DisplaySymbol ?? (symbols.Length == 1 ? symbols[0] : AgronomyUnitCatalog.Get(canonical).DisplaySymbol);
    }

    public static UnitValueDto? ProjectValue(UnitValueDto? reported, PhysicalUnits canonical, string targetSymbol,
        int precision, decimal? raw = null)
    {
        var type = AgronomyUnitCatalog.Get(canonical).Type;
        var target = AgronomyUnitCatalog.Find(targetSymbol, type);
        var alreadyDisplayed = reported?.Value is not null
            && string.Equals(reported.UnitShort, targetSymbol, StringComparison.OrdinalIgnoreCase);
        var projected = raw.HasValue && target is not null && AgronomyUnitCatalog.TryConvert(raw, canonical, target.Id, out var converted)
            ? converted : ConvertAmount(reported?.Value, type, reported?.UnitShort, targetSymbol);
        if (projected is not { } value) return null;
        var text = alreadyDisplayed && !string.IsNullOrWhiteSpace(reported!.Text)
            ? reported.Text : Format(value, targetSymbol, precision);
        return new(value, text, targetSymbol);
    }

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

    public static decimal? ConvertInterval(decimal value, UnitTypes type, string? sourceSymbol, string? targetSymbol)
        => AgronomyUnitCatalog.Find(sourceSymbol, type) is { } source
            && AgronomyUnitCatalog.Find(targetSymbol, type) is { } target
            ? UnitScale.Convert(value, source.Factor, 0m, target.Factor, 0m) : null;

    public static decimal? ConvertAmount(decimal? value, UnitTypes type, string? sourceSymbol, string targetSymbol)
    {
        if (value is null || string.IsNullOrWhiteSpace(sourceSymbol)) return null;
        if (string.Equals(sourceSymbol, targetSymbol, StringComparison.OrdinalIgnoreCase)) return value;
        var source = AgronomyUnitCatalog.Find(sourceSymbol, type);
        var target = AgronomyUnitCatalog.Find(targetSymbol, type);
        return source is not null && target is not null && AgronomyUnitCatalog.TryConvert(value, source.Id, target.Id, out var converted)
            ? converted : null;
    }

    public static int RainPrecision(string? symbol)
        => AgronomyUnitCatalog.Find(symbol, UnitTypes.Rain)?.Id is PhysicalUnits.rain_inch or PhysicalUnits.rain_cm ? 2 : 1;

    public string Format(decimal amount, int precision = 1) => Format(amount, UnitShort, precision);

    public static string Format(decimal amount, string symbol, int precision = 1)
        => $"{amount.ToString("0." + new string('#', precision), CultureInfo.CurrentCulture)} {symbol}".TrimEnd();
}
