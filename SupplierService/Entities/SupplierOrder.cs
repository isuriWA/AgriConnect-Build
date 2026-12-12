namespace SupplierService.Entities;

public class SupplierOrder
{
    public int Id { get; set; }

    /// <summary>Id of the order in FarmerService's database.</summary>
    public int SourceOrderId { get; set; }

    public int SupplyRequestId { get; set; }
    public SupplyRequest? SupplyRequest { get; set; }

    public int QuotationId { get; set; }
    public Quotation? Quotation { get; set; }

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public int? InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public string FarmerName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string DeliveryLocation { get; set; } = string.Empty;
    public DateTime ExpectedDeliveryDate { get; set; }

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Confirmed;
    public string? StatusNote { get; set; }

    // Push to FarmerService
    public CallbackStatus FarmerSyncStatus { get; set; } = CallbackStatus.NotSent;
    public int FarmerSyncAttempts { get; set; }
    public string? LastSyncError { get; set; }
    public DateTime? LastSyncAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }
}
