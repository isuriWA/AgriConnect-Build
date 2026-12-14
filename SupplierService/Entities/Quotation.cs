namespace SupplierService.Entities;

public class Quotation
{
    public int Id { get; set; }

    public int SupplyRequestId { get; set; }
    public SupplyRequest? SupplyRequest { get; set; }

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    /// <summary>Optional link to the stock item backing this quote.</summary>
    public int? InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal QuantityOffered { get; set; }
    public DateTime EstimatedDeliveryDate { get; set; }
    public string? Notes { get; set; }

    public QuotationStatus Status { get; set; } = QuotationStatus.Submitted;

    // Push to OfficerService
    public CallbackStatus OfficerSyncStatus { get; set; } = CallbackStatus.NotSent;
    public int OfficerSyncAttempts { get; set; }
    public string? LastSyncError { get; set; }
    public DateTime? LastSyncAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
