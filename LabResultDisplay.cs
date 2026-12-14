using System.Globalization;
using Lib.Enums;
using Lib.Lookups;
using Lib.Lookups.WaterTests;
using Lib.Utilities;
using MeasurementUnit = Lib.Enums.Units;

namespace AmsRecords;

/// <summary>Re-expresses a saved reading without replacing its recorded value or qualifier.</summary>
public static class LabResultDisplay
{
    static readonly UnitTypes[] SoilFamilies = [UnitTypes.SoilConcentration, UnitTypes.SoilPercent, UnitTypes.SoilEc, UnitTypes.SoilCec];

    public static UnitTypes? SoilFamily(int? storedTypeId)
        => storedTypeId is int id && SoilFamilies.Contains((UnitTypes)id) ? (UnitTypes)id : null;

    public static AgronomyUnitDefinition? SoilSource(string? symbol, UnitTypes? family)
        => family is UnitTypes type && SoilFamilies.Contains(type) ? AgronomyUnitCatalog.FindLabUnit(symbol, type) : null;

    public static AgronomyUnitDefinition? SoilSource(string? symbol, string? storedFamily)
    {
        var family = SoilFamilies.FirstOrDefault(type => UnitTypeMatcher.Matches(storedFamily, type));
        return SoilSource(symbol, family);
    }

    public static AgronomyUnitDefinition? StandardSoilScale(string? symbol, UnitTypes? family, decimal factor, decimal offset)
        => factor > 0m && offset == 0m ? SoilSource(symbol, family) : null;

    public static AgronomyUnitDefinition? WaterSource(string code, string? symbol)
    {
        if (WaterTestCatalog.Find(code) is not { } row || WaterTestCatalog.TargetUnit(row) is not { } storedUnit)
            return null;

        var definition = AgronomyUnitCatalog.Get(storedUnit);
        return AgronomyUnitCatalog.FindLabUnit(symbol, definition.Type)?.Id == storedUnit ? definition : null;
    }

    public static IReadOnlyList<AgronomyUnitDefinition> Choices(UnitTypes family)
        => AgronomyUnitCatalog.All.Where(unit => unit.Type == family).ToArray();

    public static bool CanConvert(decimal? value, string? text) => TryRead(value, text, out _);

    public static string FamilyLabel(UnitTypes family) => family switch
    {
        UnitTypes.SoilConcentration => "Soil concentration",
        UnitTypes.SoilPercent => "Soil percentage",
        UnitTypes.SoilEc => "Electrical conductivity",
        UnitTypes.SoilCec => "Cation exchange capacity",
        UnitTypes.WaterMassConcentration => "Water concentration",
        UnitTypes.WaterHardness => "Water hardness",
        UnitTypes.WaterAcidCapacity => "Acid capacity",
        _ => throw new ArgumentOutOfRangeException(nameof(family))
    };

    public static (string? Value, string? Unit) Format(decimal? value, string? text, string? recordedSymbol,
        AgronomyUnitDefinition? source, MeasurementUnit? selected, string format = "0.############################", int? precision = 6)
    {
        var display = Describe(value, text, recordedSymbol, source, selected, format, precision);
        return (display.Value, display.Symbol);
    }

    public static (string? Value, string? Symbol, MeasurementUnit? Unit) Describe(decimal? value, string? text, string? recordedSymbol,
        AgronomyUnitDefinition? source, MeasurementUnit? selected, string format = "0.############################", int? precision = 6)
    {
        if (string.Equals(recordedSymbol?.Trim(), AgronomyUnitCatalog.Get(MeasurementUnit.soil_ph).Symbol, StringComparison.OrdinalIgnoreCase))
            format = "F1";

        var target = source is null || selected is null ? null
            : AgronomyUnitCatalog.All.FirstOrDefault(unit => unit.Id == selected && unit.Type == source.Type);
        if (source is not null && target is not null && source.Id != target.Id && TryRead(value, text, out var amount)
            && (LabMeasurement.TryConvert(amount, text, source.Id, target.Id, out var converted, out var qualified, precision)
                || precision.HasValue && LabMeasurement.TryConvert(amount, text, source.Id, target.Id, out converted, out qualified)))
            return (qualified ?? converted.ToString(format, CultureInfo.CurrentCulture), target.DisplaySymbol, target.Id);

        return (string.IsNullOrWhiteSpace(text) ? value?.ToString(format, CultureInfo.CurrentCulture) : text, recordedSymbol, source?.Id);
    }

    static bool TryRead(decimal? value, string? text, out decimal amount)
    {
        amount = value.GetValueOrDefault();
        return value.HasValue ? LabMeasurement.IsValid(amount, text)
            : LabMeasurement.TryParse(text, out amount, out var qualified) && qualified is not null;
    }
}
