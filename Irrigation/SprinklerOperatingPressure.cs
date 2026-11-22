using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Irrigation;

public static class SprinklerOperatingPressure
{
    public const CatalogUnit StorageUnit = CatalogUnit.kpa;
    public const CatalogUnit EditorUnit = CatalogUnit.bar;

    public static bool IsValidStorageValue(decimal? pressureKpa) => pressureKpa is null or (> 0m and <= 2000m);

    public static decimal? ToStorage(decimal? pressureBar)
        => pressureBar is { } value ? AgronomyUnitCatalog.Convert(value, EditorUnit, StorageUnit) : null;

    public static decimal? FromStorage(decimal? pressureKpa, CatalogUnit displayUnit = EditorUnit)
        => pressureKpa is { } value ? AgronomyUnitCatalog.Convert(value, StorageUnit, displayUnit) : null;

    public static string? Format(decimal? pressureKpa, CatalogUnit displayUnit)
    {
        if (FromStorage(pressureKpa, displayUnit) is not { } pressure)
            return null;
        var format = pressure != 0m && decimal.Round(pressure, 2) == 0m ? "0.###E+0" : "0.##";
        return $"{pressure.ToString(format)} {AgronomyUnitCatalog.Get(displayUnit).DisplaySymbol}";
    }
}
