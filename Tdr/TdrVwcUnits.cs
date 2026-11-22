using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Tdr;

public static class TdrVwcUnits
{
    public const CatalogUnit Canonical = CatalogUnit.soil_percent;
    public const CatalogUnit Fraction = CatalogUnit.soil_fraction;

    public static CatalogUnit DisplayUnit(CatalogUnit? unit) => unit == Fraction ? Fraction : Canonical;
    public static string DisplaySymbol(CatalogUnit unit) => unit == Fraction ? "m³/m³" : "%";
    public static int DisplayDecimals(CatalogUnit unit) => unit == Fraction ? 3 : 1;

    public static string DisplayNumber(decimal percent, CatalogUnit unit)
        => AgronomyUnitCatalog.Convert(percent, Canonical, DisplayUnit(unit)).ToString($"F{DisplayDecimals(unit)}");

    public static string Display(decimal? percent, CatalogUnit unit)
        => percent is decimal value
            ? DisplayNumber(value, unit) + (unit == Fraction ? " " : "") + DisplaySymbol(unit)
            : "—";

    public static bool AreValidOverrides(decimal? dry, decimal? wet)
        => dry is null && wet is null
            || dry is decimal low && wet is decimal high && TryThresholds(low, high, Canonical, out _, out _);

    public static bool TryThresholds(decimal dry, decimal wet, CatalogUnit unit, out decimal dryPercent, out decimal wetPercent)
    {
        dryPercent = wetPercent = 0;
        if (!AgronomyUnitCatalog.TryConvert(dry, unit, Canonical, out var convertedDry)
            || !AgronomyUnitCatalog.TryConvert(wet, unit, Canonical, out var convertedWet)
            || convertedDry is not decimal low || convertedWet is not decimal high
            || low < 0 || high > 100 || low >= high)
            return false;
        dryPercent = decimal.Round(low, 2, MidpointRounding.AwayFromZero);
        wetPercent = decimal.Round(high, 2, MidpointRounding.AwayFromZero);
        return dryPercent < wetPercent;
    }
}
