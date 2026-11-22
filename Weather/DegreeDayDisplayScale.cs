using System.Globalization;
using Lib.Enums;
using Lib.Utilities;
using PhysicalUnits = Lib.Enums.Units;

namespace AmsRecords.Weather;

public sealed class DegreeDayDisplayScale
{
    static readonly AgronomyUnitDefinition Celsius = AgronomyUnitCatalog.Get(PhysicalUnits.celsius);
    readonly AgronomyUnitDefinition _temperature;

    public DegreeDayDisplayScale(string? temperatureSymbol)
        => _temperature = AgronomyUnitCatalog.Find(temperatureSymbol, UnitTypes.Temperature)
            ?? Celsius;

    public static string CanonicalSymbol => AgronomyConverterCatalog.DegreeDaySymbol(Celsius.Symbol);
    public string Symbol => AgronomyConverterCatalog.DegreeDaySymbol(_temperature.Symbol);

    public decimal? Convert(decimal? celsiusDegreeDays)
        => celsiusDegreeDays is { } value
            ? Math.Round(UnitScale.FromBaseInterval(value, _temperature.Factor), 2, MidpointRounding.AwayFromZero)
            : null;

    public string Format(decimal? celsiusDegreeDays, string format = "0.##")
        => Convert(celsiusDegreeDays) is { } value
            ? $"{value.ToString(format, CultureInfo.CurrentCulture)} {Symbol}" : "—";
}
