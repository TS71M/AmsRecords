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

    public string Unit => AgronomyConverterCatalog.ClippingYieldSymbol(_volume.Id, _surface.Id);
    public string DailyUnit => Unit + "/day";
    public AgronomyUnitDefinition VolumeUnit => _volume;
    public AgronomyUnitDefinition SurfaceUnit => _surface;
    decimal Factor => AgronomyConverterCatalog.ClippingYieldFactor(_volume.Id, _surface.Id);

    public ClippingYieldDisplay WithUnits(CatalogUnit? volume, CatalogUnit? surface)
        => new(FindUnit(volume, UnitTypes.Volume)?.Symbol ?? _volume.Symbol,
            FindUnit(surface, UnitTypes.Surface)?.Symbol ?? _surface.Symbol);

    public static AgronomyUnitDefinition? FindUnit(CatalogUnit? selected, UnitTypes family)
        => selected.HasValue ? AgronomyUnitCatalog.All.FirstOrDefault(unit => unit.Id == selected && unit.Type == family) : null;

    public static ClippingYieldDisplay? FromDailyUnit(string? label)
    {
        if (label?.Split('/', StringSplitOptions.TrimEntries) is not [var volume, var surface, "day"]
            || AgronomyUnitCatalog.FindExplicitVolume(volume) is not { } numerator
            || AgronomyUnitCatalog.Find(surface, UnitTypes.Surface) is not { } denominator) return null;
        return new(numerator.Symbol, denominator.Symbol);
    }

    public bool TryReexpressDaily(decimal? value, decimal? canonical, ClippingYieldDisplay target, out decimal? converted)
    {
        try
        {
            decimal? basis = canonical ?? (value is { } amount ? (decimal?)UnitScale.ToBase(amount, Factor, 0m) : null);
            converted = target.Convert(basis);
            return true;
        }
        catch (OverflowException)
        {
            converted = null;
            return false;
        }
    }

    public decimal? Convert(decimal? mlPerSquareMetre)
        => mlPerSquareMetre is decimal value ? Convert(value) : null;

    public decimal Convert(decimal mlPerSquareMetre)
        => UnitScale.FromBase(mlPerSquareMetre, Factor, 0m);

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
