using Lib.Enums;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Procural;

public static class ProcurementReceivingPolicy
{
    public const int QuantityDecimals = 3;

    public static CatalogUnit? PhysicalOrderUnit(string? label)
        => (AgronomyUnitCatalog.Find(label, UnitTypes.Mass) ?? AgronomyUnitCatalog.Find(label, UnitTypes.Volume))?.Id;

    public static string? DisplayQuantityUnit(string? label)
        => PhysicalOrderUnit(label) is { } unit ? AgronomyUnitCatalog.Get(unit).DisplaySymbol : label;

    public static bool SameQuantityUnit(string? first, string? second)
        => string.Equals(first?.Trim(), second?.Trim(), StringComparison.OrdinalIgnoreCase)
            || PhysicalOrderUnit(first) is { } unit && unit == PhysicalOrderUnit(second);

    public static bool TryConvertStockQuantity(decimal quantity, string? sourceLabel, string? stockLabel, out decimal stock)
    {
        stock = quantity;
        if (string.IsNullOrWhiteSpace(sourceLabel) || string.IsNullOrWhiteSpace(stockLabel)) return false;
        if (string.Equals(sourceLabel, stockLabel, StringComparison.Ordinal)) return true;
        if (PhysicalOrderUnit(sourceLabel) is not { } source || PhysicalOrderUnit(stockLabel) is not { } target
            || !AgronomyUnitCatalog.TryConvert(quantity, source, target, out var converted) || converted is not { } amount
            || quantity != 0 && amount == 0)
            return false;
        stock = amount;
        return true;
    }

    public static bool TryNormalizeQuantity(decimal entered, CatalogUnit? enteredUnit, CatalogUnit? orderUnit, out decimal quantity)
        => TryConvertQuantity(entered, enteredUnit, orderUnit, out quantity)
            && new ProcurementReceiptQuantityAttribute().IsValid(quantity);

    internal static bool TryConvertQuantity(decimal entered, CatalogUnit? enteredUnit, CatalogUnit? orderUnit, out decimal quantity)
    {
        quantity = entered;
        if (entered < 0) return false;
        if (enteredUnit.HasValue)
        {
            if (!orderUnit.HasValue || !AgronomyUnitCatalog.TryConvertAtPrecision(
                    entered, enteredUnit.Value, orderUnit.Value, QuantityDecimals, out var converted))
                return false;
            quantity = converted!.Value;
        }
        return true;
    }

    public static bool CanRecordDelivery(Lib.Enums.ProcurementPurchaseOrderStatus status)
        => status is Lib.Enums.ProcurementPurchaseOrderStatus.Placed or Lib.Enums.ProcurementPurchaseOrderStatus.PartiallyReceived;

    public static string? ValidateLine(
        decimal quantityOrdered,
        decimal quantityAlreadyReceived,
        decimal quantityReceived,
        decimal quantityRejected,
        string? discrepancyReason)
    {
        if (quantityOrdered <= 0 || quantityAlreadyReceived < 0 || quantityReceived < 0 || quantityRejected < 0)
            return "Quantities cannot be negative and the ordered quantity must be positive.";

        if (decimal.Round(quantityReceived, QuantityDecimals) != quantityReceived
            || decimal.Round(quantityRejected, QuantityDecimals) != quantityRejected)
            return "Received and rejected quantities must have at most three decimal places.";

        if (quantityAlreadyReceived > quantityOrdered)
            return "The stored received quantity exceeds the order quantity.";

        if (quantityAlreadyReceived + quantityReceived > quantityOrdered)
            return "A received quantity exceeds the outstanding order quantity.";

        if (quantityRejected > 0 && string.IsNullOrWhiteSpace(discrepancyReason))
            return "Rejected quantities require a discrepancy reason.";

        return null;
    }
}
