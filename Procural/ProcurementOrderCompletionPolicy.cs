using Lib.Enums;

namespace AmsRecords.Procural;

public static class ProcurementOrderCompletionPolicy
{
    public const string PlaceAction = "place";
    public const string CancelAction = "cancel";
    public const string CloseAction = "close";
    public const string ReconcileAction = "reconcile-inventory";

    public static string? ReviewPermission(string action) => action switch
    {
        PlaceAction or CancelAction => ProcurementPermissionCatalog.PlaceOrder,
        CloseAction or ReconcileAction => ProcurementPermissionCatalog.ReceiveOrder,
        _ => null
    };

    public static bool CanReviewAction(string action, ProcurementWorkflowDtos.ProcurementPurchaseOrderDto order, bool stockEnabled) => action switch
    {
        PlaceAction => order.Status == ProcurementPurchaseOrderStatus.Draft && string.IsNullOrWhiteSpace(order.PlacementBlockReason),
        CancelAction => order.Status is ProcurementPurchaseOrderStatus.Draft or ProcurementPurchaseOrderStatus.Placed && order.Receipts.Count == 0,
        CloseAction => CanClose(order.Status, order.InventoryHandoffStatus),
        ReconcileAction => stockEnabled && CanReconcileInventory(order.Status, order.InventoryHandoffStatus, order.Receipts.Count > 0),
        _ => false
    };

    public static bool CanReconcileInventory(ProcurementPurchaseOrderStatus status, ProcurementInventoryHandoffStatus handoff, bool hasReceipts)
        => hasReceipts
            && status is ProcurementPurchaseOrderStatus.PartiallyReceived or ProcurementPurchaseOrderStatus.FullyReceived or ProcurementPurchaseOrderStatus.Closed
            && handoff is ProcurementInventoryHandoffStatus.Pending or ProcurementInventoryHandoffStatus.Failed;

    public static bool CanClose(ProcurementPurchaseOrderStatus status, ProcurementInventoryHandoffStatus handoff)
        => status == ProcurementPurchaseOrderStatus.FullyReceived
            && handoff is ProcurementInventoryHandoffStatus.NotRequired or ProcurementInventoryHandoffStatus.Completed;
}
