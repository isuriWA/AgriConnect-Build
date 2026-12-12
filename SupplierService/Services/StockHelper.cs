using SupplierService.Data;
using SupplierService.Entities;

namespace SupplierService.Services;

/// <summary>Single place that changes stock so every change leaves a StockMovement row.</summary>
internal static class StockHelper
{
    public static void Apply(SupplierDbContext db, InventoryItem item, decimal change,
        StockMovementType type, string? reason, int? orderId = null)
    {
        var balance = item.QuantityInStock + change;
        if (balance < 0)
            throw new ConflictException($"Insufficient stock for '{item.Name}'. Available: {item.QuantityInStock} {item.Unit}.");

        item.QuantityInStock = balance;
        item.UpdatedAt = DateTime.UtcNow;

        db.StockMovements.Add(new StockMovement
        {
            InventoryItemId = item.Id,
            Type = type,
            QuantityChange = change,
            BalanceAfter = balance,
            Reason = reason,
            SupplierOrderId = orderId
        });
    }
}
