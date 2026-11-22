using System.Globalization;
using Lib.Enums;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.FieldMeasurements;

/// <summary>View units for stored mL/m² values. The daily time basis stays the same.</summary>
public sealed class ClippingYieldDisplay(string? volume = null, string? surface = null)
{
    readonly AgronomyUnitDefinition _volume = AgronomyUnitCatalog.Find(volume, UnitTypes.Volume)
        ?? AgronomyUnitCatalog.Get(CatalogUnit.ml);
    readonly AgronomyUnitDefinition _surface = AgronomyUnitCatalog.Find(surface, UnitTypes.Surface)
        ?? AgronomyUnitCatalog.Get(CatalogUnit.m2);

    public string Unit => $"{(_volume.Id == CatalogUnit.ml ? "mL" : _volume.DisplaySymbol)}/{_surface.DisplaySymbol.Replace('2', '²')}";
    public string DailyUnit => Unit + "/day";

    public decimal? Convert(decimal? mlPerSquareMetre)
        => mlPerSquareMetre is decimal value ? Convert(value) : null;

    public decimal Convert(decimal mlPerSquareMetre)
        => AgronomyUnitCatalog.Convert(mlPerSquareMetre, CatalogUnit.ml, _volume.Id)
            * AgronomyUnitCatalog.Convert(1m, _surface.Id, CatalogUnit.m2);

    public string Text(decimal? canonicalYield) => Format(Convert(canonicalYield));

    public static string Format(decimal? value)
    {
        if (value is not { } amount) return "—";
        var magnitude = Math.Abs(amount);
        var format = magnitude switch
        {
            0m or >= .01m => "0.##",
            >= .000001m => "0.######",
            _ => "0.##E+0"
        };
        return amount.ToString(format, CultureInfo.CurrentCulture);
    }
}
