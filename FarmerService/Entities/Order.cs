namespace FarmerService.Entities;

/// <summary>The order created when a farmer confirms one approved quotation. One order per supply request.</summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Human-friendly code such as ORD-2026-00007.</summary>
    public string OrderNumber { get; set; } = string.Empty;

    public int SupplyRequestId { get; set; }
    public SupplyRequest? SupplyRequest { get; set; }

    public int FarmerId { get; set; }
    public Farmer? Farmer { get; set; }

    public int ApprovedQuotationId { get; set; }
    public ApprovedQuotation? ApprovedQuotation { get; set; }

    // Copied from the quotation and request at the time of confirmation, so the order never changes afterwards
    public int SourceQuotationId { get; set; }
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string DeliveryLocation { get; set; } = string.Empty;
    public DateTime ExpectedDeliveryDate { get; set; }
    public string? DeliveryInstructions { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Confirmed;
    public DateTime ConfirmedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? DeliveryNotes { get; set; }

    // Delivery of the order to the Supplier service
    public SyncStatus SupplierSyncStatus { get; set; } = SyncStatus.NotSent;
    public int SupplierSyncAttempts { get; set; }
    public DateTime? LastSupplierSyncAt { get; set; }
    public string? LastSupplierSyncError { get; set; }
}
