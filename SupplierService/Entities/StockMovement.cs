namespace SupplierService.Entities;

/// <summary>Audit trail of every stock change (restock, manual adjustment, order deduction/return).</summary>
public class StockMovement
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public StockMovementType Type { get; set; }
    public decimal QuantityChange { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Reason { get; set; }
    public int? SupplierOrderId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
