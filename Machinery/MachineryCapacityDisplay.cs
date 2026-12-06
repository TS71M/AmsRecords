using System.Globalization;
using Lib.Enums;
using Lib.Utilities;
using CapacityUnit = Lib.Enums.Units;

namespace AmsRecords.Machinery;

public static class MachineryCapacityDisplay
{
    public static AgronomyUnitDefinition? Resolve(string? symbol, string? storedType)
    {
        if (!string.IsNullOrWhiteSpace(storedType))
        {
            var unit = AgronomyUnitCatalog.FindForStoredType(symbol, storedType);
            return unit?.Type is UnitTypes.Mass or UnitTypes.Volume ? unit : null;
        }

        // Older responses do not carry the persisted unit type.
        var mass = AgronomyUnitCatalog.Find(symbol, UnitTypes.Mass);
        var volume = AgronomyUnitCatalog.Find(symbol, UnitTypes.Volume);
        return mass is null ? volume : volume is null ? mass : null;
    }

    public static string Format(decimal amount, string? symbol, string? storedType, CapacityUnit? massUnit = null, CapacityUnit? volumeUnit = null)
    {
        var source = Resolve(symbol, storedType);
        var displaySymbol = source?.DisplaySymbol ?? symbol;
        var target = source?.Type == UnitTypes.Mass ? massUnit : volumeUnit;
        if (source is not null && target is CapacityUnit destination
            && AgronomyUnitCatalog.TryConvert(amount, source.Id, destination, out var converted) && converted is decimal value)
        {
            amount = value;
            displaySymbol = AgronomyUnitCatalog.Get(destination).DisplaySymbol;
        }

        return FormatQuantity(amount, displaySymbol);
    }

    internal static string FormatQuantity(decimal amount, string? displaySymbol)
    {
        var format = amount is not 0m && Math.Abs(amount) < 0.0000005m ? "0.###E+0" : "0.######";
        return $"{amount.ToString(format, CultureInfo.CurrentCulture)} {displaySymbol}".TrimEnd();
    }
}
