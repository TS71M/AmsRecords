using System.Globalization;
using Lib.Enums;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.FieldMeasurements;

public static class TurfLengthDisplay
{
    public const int GreenSpeedStoragePrecision = 2;
    public const int CuttingHeightStoragePrecision = 6;

    public static string GreenSpeed(decimal? value) => Format(value, 2, "0.00");
    public static string CuttingHeight(decimal? value) => Format(value, 3, "0.000");
    public static string Alternate(decimal? value) => Format(value, 6, "0.######");

    public static AgronomyUnitDefinition? FindHistoryUnit(CatalogUnit? selected)
        => AgronomyUnitCatalog.All.FirstOrDefault(unit => unit.Type == UnitTypes.Length && unit.Id == selected);

    public static bool TryReexpress(decimal original, decimal? canonicalMetres, AgronomyUnitDefinition? source,
        AgronomyUnitDefinition target, out decimal value)
    {
        value = default;
        var sourceId = canonicalMetres.HasValue ? CatalogUnit.m : source?.Id;
        if (sourceId is not { } unit || !AgronomyUnitCatalog.TryConvert(canonicalMetres ?? original, unit, target.Id, out var converted)
            || converted is not { } length) return false;
        value = length;
        return true;
    }
    public static string Compact(decimal? value) => Compact(value, CultureInfo.CurrentCulture);
    public static string Compact(decimal? value, CultureInfo culture) => Format(value, 3, "0.###", culture);

    static string Format(decimal? value, int precision, string format, CultureInfo? culture = null)
        => value is { } amount
            ? amount.ToString(amount != 0m && Math.Round(amount, precision, MidpointRounding.AwayFromZero) == 0m
                ? "0.###E+0" : format, culture ?? CultureInfo.CurrentCulture)
            : string.Empty;
}
