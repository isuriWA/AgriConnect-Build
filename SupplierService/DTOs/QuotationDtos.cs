using System.ComponentModel.DataAnnotations;
using SupplierService.Entities;

namespace SupplierService.DTOs;

public class CreateQuotationDto
{
    [Required]
    public int SupplyRequestId { get; set; }

    /// <summary>Optional: the stock item this quote is served from. Stock must cover the quantity offered.</summary>
    public int? InventoryItemId { get; set; }

    [Range(0.01, 100000000)]
    public decimal UnitPrice { get; set; }

    [Range(0.01, 100000000)]
    public decimal QuantityOffered { get; set; }

    [Required]
    public DateTime? EstimatedDeliveryDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public record QuotationResponseDto(
    int Id, int SupplyRequestId, string RequestReference, string ItemName, string FarmerName,
    int? InventoryItemId, decimal UnitPrice, decimal QuantityOffered, decimal TotalPrice,
    DateTime EstimatedDeliveryDate, string? Notes, QuotationStatus Status,
    CallbackStatus OfficerSyncStatus, int OfficerSyncAttempts, string? LastSyncError, DateTime CreatedAt);
