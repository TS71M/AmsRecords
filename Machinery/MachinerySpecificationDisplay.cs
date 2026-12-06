using Lib.Enums;
using Lib.Planning;
using Lib.Utilities;
using static AmsRecords.Machinery.MachineryDtos;

namespace AmsRecords.Machinery;

public static class MachinerySpecificationDisplay
{
    public static AgronomyUnitDefinition? WidthUnit(MachineryListDto machine)
        => Resolve(machine.WorkingWidthUnit, machine.WorkingWidthUnitType, UnitTypes.Length);

    public static FertilizerRateDefinition? RateUnit(MachineryListDto machine)
    {
        var quantity = MachineryCapacityDisplay.Resolve(machine.DefaultApplicationRateUnit, machine.DefaultApplicationRateUnitType);
        var area = Resolve(machine.DefaultApplicationAreaUnit, machine.DefaultApplicationAreaUnitType, UnitTypes.Surface);
        return quantity is not null && area is not null ? new(default, quantity.Id, area.Id) : null;
    }

    public static string Width(MachineryListDto machine, Lib.Enums.Units? chosen)
    {
        if (machine.WorkingWidth is not decimal amount) return "—";
        var source = WidthUnit(machine);
        if (source is not null && chosen is { } target
            && AgronomyUnitCatalog.TryConvert(amount, source.Id, target, out var converted) && converted is decimal width)
            return MachineryCapacityDisplay.FormatQuantity(width, AgronomyUnitCatalog.Get(target).DisplaySymbol);
        return MachineryCapacityDisplay.FormatQuantity(amount, source?.DisplaySymbol ?? machine.WorkingWidthUnit);
    }

    public static string Rate(MachineryListDto machine, FertilizerRateDefinition? massRate, FertilizerRateDefinition? volumeRate)
    {
        if (machine.DefaultApplicationRate is not decimal amount) return "—";
        if (RateUnit(machine) is not { } source)
        {
            var label = string.Join('/', new[] { machine.DefaultApplicationRateUnit, machine.DefaultApplicationAreaUnit }
                .Where(unit => !string.IsNullOrWhiteSpace(unit)));
            return MachineryCapacityDisplay.FormatQuantity(amount, label);
        }

        var target = source.QuantityUnit == FertilizerProductQuantityUnit.Kilograms ? massRate : volumeRate;
        if (target is not null && target.QuantityUnit == source.QuantityUnit)
        {
            try { return MachineryCapacityDisplay.FormatQuantity(FertilizerRateDefinitions.Convert(amount, source, target), target.Label); }
            catch (ArithmeticException) { }
        }
        return MachineryCapacityDisplay.FormatQuantity(amount, source.Label);
    }

    static AgronomyUnitDefinition? Resolve(string label, string? storedType, UnitTypes expected)
        => string.IsNullOrWhiteSpace(storedType) || UnitTypeMatcher.Matches(storedType, expected)
            ? AgronomyUnitCatalog.Find(label, expected) : null;
}
