using System.ComponentModel.DataAnnotations;
using SupplierService.Entities;

namespace SupplierService.DTOs;

public class CreateInventoryItemDto
{
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Unit { get; set; } = "kg";

    [Range(0, 100000000)]
    public decimal QuantityInStock { get; set; }

    [Range(0.01, 100000000)]
    public decimal UnitPrice { get; set; }

    [Range(0, 100000000)]
    public decimal ReorderLevel { get; set; }
}

public class UpdateInventoryItemDto
{
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Unit { get; set; } = "kg";

    [Range(0.01, 100000000)]
    public decimal UnitPrice { get; set; }

    [Range(0, 100000000)]
    public decimal ReorderLevel { get; set; }

    public bool IsActive { get; set; } = true;
}

public class StockAdjustmentDto
{
    /// <summary>Positive to add stock (restock), negative to remove (damage/loss/correction).</summary>
    [Required]
    public decimal? QuantityChange { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

public record InventoryItemResponseDto(
    int Id, string Name, string Category, string Unit, decimal QuantityInStock, decimal UnitPrice,
    decimal ReorderLevel, bool IsLowStock, bool IsActive, DateTime CreatedAt, DateTime UpdatedAt);

public record StockMovementResponseDto(
    int Id, int InventoryItemId, StockMovementType Type, decimal QuantityChange, decimal BalanceAfter,
    string? Reason, int? SupplierOrderId, DateTime CreatedAt);
