using System.Globalization;
using Lib.Enums;
using Lib.Utilities;
using static AmsRecords.Units.UnitDtos;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Units;

public enum AdaptiveUnitQuantity
{
    Length,
    Surface,
    Volume,
    Mass
}

public sealed record AdaptiveUnitValue(
    decimal CanonicalValue,
    string CanonicalUnitShort,
    decimal DisplayValue,
    UnitDto Unit)
{
    public string UnitShort => Unit.UnitShort;

    public string Text(CultureInfo? culture = null)
        => $"{FormatReadable(DisplayValue, culture)} {UnitShort}".Trim();

    public string ExactText(CultureInfo? culture = null)
        => $"{FormatExact(CanonicalValue, culture)} {CanonicalUnitShort}".Trim();

    public string InputValue
        => DisplayValue.ToString("0.##########", CultureInfo.InvariantCulture);

    static string FormatReadable(decimal value, CultureInfo? culture)
    {
        culture ??= CultureInfo.CurrentCulture;
        var absolute = Math.Abs(value);
        var precision = absolute switch
        {
            >= 100m => 1,
            >= 10m => 1,
            >= 1m => 2,
            _ => 3
        };
        var rounded = Math.Round(value, precision, MidpointRounding.AwayFromZero);
        if (rounded == 0m && value != 0m)
            return value.ToString("0.###E+0", culture);
        var format = rounded == decimal.Truncate(rounded)
            ? "N0"
            : $"N{precision}";
        return rounded.ToString(format, culture);
    }

    static string FormatExact(decimal value, CultureInfo? culture)
    {
        culture ??= CultureInfo.CurrentCulture;
        return value.ToString("#,0.##########", culture);
    }
}

/// <summary>
/// Selects a readable display scale while preserving a canonical database value.
/// A user's preferred unit determines metric/imperial family; the magnitude then
/// selects the most readable unit within that family.
/// </summary>
public static class AdaptiveUnitFormatter
{
    static readonly string[] MetricLength = ["mm", "cm", "m", "km"];
    static readonly IReadOnlyList<UnitDto> StandardSurfaceUnits = AgronomyUnitCatalog.All
        .Where(unit => unit.Type == UnitTypes.Surface)
        .Select(unit => new UnitDto(Guid.Empty, unit.Id == CatalogUnit.acre ? "ac" : unit.DisplaySymbol.Replace('2', '²'),
            unit.Name, unit.IsBase, unit.Factor, unit.Offset, 2, Guid.Empty, "Surface"))
        .ToArray();

    public static AdaptiveUnitValue Surface(decimal squareMetres, UnitDto? preferredUnit = null)
        => Create(squareMetres, AdaptiveUnitQuantity.Surface, StandardSurfaceUnits, preferredUnit);

    public static AdaptiveUnitValue SurfaceForSymbol(decimal squareMetres, string? preferredSymbol)
        => Surface(squareMetres, Find(StandardSurfaceUnits, preferredSymbol));

    public static AdaptiveUnitValue Create(
        decimal canonicalValue,
        AdaptiveUnitQuantity quantity,
        IEnumerable<UnitDto> availableUnits,
        UnitDto? preferredUnit = null)
    {
        var units = availableUnits.Where(x => x.ConversionFactor > 0).ToList();
        var canonicalShort = quantity switch
        {
            AdaptiveUnitQuantity.Length => "m",
            AdaptiveUnitQuantity.Surface => "m²",
            AdaptiveUnitQuantity.Volume => "l",
            AdaptiveUnitQuantity.Mass => "g",
            _ => throw new ArgumentOutOfRangeException(nameof(quantity), quantity, null)
        };
        var canonicalUnit = Find(units, canonicalShort)
            ?? units.FirstOrDefault(x => x.IsBase)
            ?? throw new InvalidOperationException($"No canonical unit is available for {quantity}.");

        var preference = preferredUnit?.ConversionFactor > 0 ? preferredUnit : null;
        var imperial = preference is not null && IsImperial(quantity, preference.UnitShort);
        // Keep explicit US/Imperial volume preferences: adaptive switching must
        // never turn an Imperial gallon into an unqualified US gallon.
        var preserveVolume = quantity == AdaptiveUnitQuantity.Volume && preference is not null
            && AgronomyUnitCatalog.Find(preference.UnitShort, UnitTypes.Volume) is { } volume
            && volume.Id is not (CatalogUnit.l or CatalogUnit.ml or CatalogUnit.m3);
        var preserveLandMeasure = preference is not null && (quantity switch
        {
            AdaptiveUnitQuantity.Length => AgronomyUnitCatalog.Find(preference.UnitShort, UnitTypes.Length)?.Id == CatalogUnit.survey_foot,
            AdaptiveUnitQuantity.Surface => AgronomyUnitCatalog.Find(preference.UnitShort, UnitTypes.Surface)?.Id is { } areaUnit
                && (areaUnit is CatalogUnit.survey_ft2 or CatalogUnit.survey_acre or CatalogUnit.square_mile or CatalogUnit.survey_square_mile
                    or CatalogUnit.square_rod or CatalogUnit.survey_square_rod or CatalogUnit.square_chain or CatalogUnit.survey_square_chain
                    || AgronomyUnitCatalog.IsRegionalLandUnit(areaUnit)),
            _ => false
        });
        var targetUnit = (canonicalValue == 0m || preserveVolume || preserveLandMeasure ? preference : null)
            ?? Find(units, SelectTargetShort(canonicalValue, quantity, imperial)) ?? preference ?? canonicalUnit;
        var displayValue = FromCanonical(canonicalValue, targetUnit);
        if (quantity == AdaptiveUnitQuantity.Surface
            && AgronomyUnitCatalog.Find(targetUnit.UnitShort, UnitTypes.Surface) is { } land
            && AgronomyUnitCatalog.IsRegionalLandUnit(land.Id))
            targetUnit = targetUnit with { UnitShort = land.DisplaySymbol };

        return new AdaptiveUnitValue(canonicalValue, canonicalUnit.UnitShort, displayValue, targetUnit);
    }

    public static decimal ToCanonical(decimal displayValue, UnitDto unit)
    {
        if (unit.ConversionFactor <= 0)
            throw new InvalidOperationException($"Invalid conversion factor for {unit.UnitShort}.");

        return Lib.Utilities.UnitScale.ToBase(displayValue, unit.ConversionFactor, unit.OffSet);
    }

    public static UnitDto? Find(IEnumerable<UnitDto> units, string? unitShort)
        => string.IsNullOrWhiteSpace(unitShort)
            ? null
            : units.FirstOrDefault(x => string.Equals(x.UnitShort, unitShort, StringComparison.Ordinal))
                ?? units.FirstOrDefault(x => AgronomyUnitCatalog.UnitLabelsEqual(x.UnitShort, unitShort))
                ?? units.FirstOrDefault(x => SamePhysicalUnit(x.UnitShort, unitShort));

    static bool SamePhysicalUnit(string left, string right)
        => new[] { Lib.Enums.UnitTypes.Mass, Lib.Enums.UnitTypes.Volume, Lib.Enums.UnitTypes.Length, Lib.Enums.UnitTypes.Surface }
            .Any(type => Lib.Utilities.AgronomyUnitCatalog.Find(left, type) is { } unit
                && Lib.Utilities.AgronomyUnitCatalog.Find(right, type)?.Id == unit.Id);

    static decimal FromCanonical(decimal canonicalValue, UnitDto unit)
        => Lib.Utilities.UnitScale.FromBase(canonicalValue, unit.ConversionFactor, unit.OffSet);

    static bool IsImperial(AdaptiveUnitQuantity quantity, string unitShort)
        => quantity switch
        {
            AdaptiveUnitQuantity.Length => AgronomyUnitCatalog.Find(unitShort, UnitTypes.Length)?.Id
                is CatalogUnit.inch or CatalogUnit.feet or CatalogUnit.yd or CatalogUnit.mile,
            AdaptiveUnitQuantity.Surface => AgronomyUnitCatalog.Find(unitShort, UnitTypes.Surface)?.Id
                is CatalogUnit.in2 or CatalogUnit.M_ft2 or CatalogUnit.ft2 or CatalogUnit.yd2 or CatalogUnit.acre,
            AdaptiveUnitQuantity.Mass => AgronomyUnitCatalog.Find(unitShort, UnitTypes.Mass)?.Id
                is CatalogUnit.oz or CatalogUnit.lb or CatalogUnit.stone or CatalogUnit.short_ton or CatalogUnit.long_ton,
            _ => false
        };

    static string SelectTargetShort(decimal canonicalValue, AdaptiveUnitQuantity quantity, bool imperial)
    {
        var absolute = Math.Abs(canonicalValue);
        return (quantity, imperial) switch
        {
            (AdaptiveUnitQuantity.Length, false) => absolute switch
            {
                < 0.01m => "mm",
                >= 1000m => "km",
                _ => "m"
            },
            (AdaptiveUnitQuantity.Length, true) => Lib.Utilities.AgronomyUnitCatalog.Convert(absolute, Lib.Enums.Units.m, Lib.Enums.Units.feet) switch
            {
                < 1m => "in",
                >= 5280m => "mi",
                _ => "ft"
            },
            (AdaptiveUnitQuantity.Surface, false) => absolute switch
            {
                >= 10_000_000m => "km²",
                >= 10_000m => "ha",
                _ => "m²"
            },
            (AdaptiveUnitQuantity.Surface, true) => absolute >= Lib.Utilities.AgronomyUnitCatalog.Get(Lib.Enums.Units.acre).Factor ? "ac" : "ft²",
            (AdaptiveUnitQuantity.Volume, _) => absolute switch
            {
                < 1m => "ml",
                >= 1000m => "m³",
                _ => "l"
            },
            (AdaptiveUnitQuantity.Mass, false) => absolute switch
            {
                < 1m => "mg",
                >= 1_000_000m => "t",
                >= 1000m => "kg",
                _ => "g"
            },
            (AdaptiveUnitQuantity.Mass, true) => absolute >= Lib.Utilities.AgronomyUnitCatalog.Convert(1m, Lib.Enums.Units.lb, Lib.Enums.Units.g) ? "lb" : "oz",
            _ => throw new ArgumentOutOfRangeException(nameof(quantity), quantity, null)
        };
    }
}
