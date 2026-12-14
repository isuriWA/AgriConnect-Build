namespace SupplierService.Entities;

public enum SupplyRequestStatus
{
    Open,
    Closed,
    Cancelled
}

public enum QuotationStatus
{
    Submitted,
    Withdrawn,
    Ordered,
    Cancelled
}

public enum CallbackStatus
{
    NotSent,
    Sent,
    Failed
}

public enum DeliveryStatus
{
    Confirmed,
    Processing,
    Dispatched,
    Delivered,
    Cancelled
}

public enum StockMovementType
{
    Restock,
    Adjustment,
    OrderDeduction,
    OrderReturn
}
