using Lib.Utilities;

namespace AmsRecords.Procural;

public sealed record ConvertedSupplierTerms(decimal? PackSize, decimal? UnitPrice, decimal? MinimumOrderQty, bool Rounded);

public static class ProcurementSupplierTermsConversion
{
    public const int QuantityPrecision = 3;
    public const int PricePrecision = 2;
    public const int StoragePrecision = 18;

    const decimal QuantityLimit = 1_000_000_000_000_000m;
    const decimal PriceLimit = 10_000_000_000_000_000m;

    public static bool FitsQuantity(decimal value)
        => value >= 0m && value < QuantityLimit && decimal.Round(value, QuantityPrecision) == value;

    public static bool FitsPrice(decimal value)
        => value >= 0m && value < PriceLimit && decimal.Round(value, PricePrecision) == value;

    public static bool CanConvert(string? source, string? destination)
        => !ProcurementReceivingPolicy.SameQuantityUnit(source, destination)
            && ProcurementReceivingPolicy.TryConvertStockQuantity(1m, source, destination, out _);

    public static ConvertedSupplierTerms? Prepare(decimal? packSize, decimal? unitPrice, decimal? minimumOrder,
        string? source, string? destination)
    {
        if (!CanConvert(source, destination)) return null;
        var from = ProcurementReceivingPolicy.PhysicalOrderUnit(source)!.Value;
        var to = ProcurementReceivingPolicy.PhysicalOrderUnit(destination)!.Value;
        if (!AgronomyUnitCatalog.TryConvert(packSize, from, to, out var pack)
            || !AgronomyUnitCatalog.TryConvert(minimumOrder, from, to, out var minimum)
            // The price is per unit, so the conversion direction is reversed.
            || !AgronomyUnitCatalog.TryConvert(unitPrice, to, from, out var price))
            return null;

        var stagedPack = Round(pack, QuantityPrecision);
        var stagedMinimum = Round(minimum, QuantityPrecision);
        var stagedPrice = Round(price, PricePrecision);
        if (!Fits(packSize, stagedPack, QuantityLimit)
            || !Fits(minimumOrder, stagedMinimum, QuantityLimit)
            || !Fits(unitPrice, stagedPrice, PriceLimit))
            return null;
        return new(stagedPack, stagedPrice, stagedMinimum, stagedPack != pack || stagedPrice != price || stagedMinimum != minimum);
    }

    static decimal? Round(decimal? value, int precision)
        => value.HasValue ? decimal.Round(value.Value, precision, MidpointRounding.AwayFromZero) : null;

    static bool Fits(decimal? original, decimal? rounded, decimal exclusiveMaximum)
        => rounded is null || (rounded != 0m || original == 0m)
            && rounded > -exclusiveMaximum && rounded < exclusiveMaximum;
}
