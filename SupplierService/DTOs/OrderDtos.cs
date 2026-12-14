using System.ComponentModel.DataAnnotations;
using SupplierService.Entities;

namespace SupplierService.DTOs;

public class UpdateDeliveryStatusDto
{
    [Required]
    public DeliveryStatus? Status { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public class CancelOrderDto
{
    [StringLength(500)]
    public string? Reason { get; set; }
}

public record OrderResponseDto(
    int Id, int SourceOrderId, int SupplyRequestId, int QuotationId, string FarmerName, string ItemName,
    decimal Quantity, decimal UnitPrice, decimal TotalPrice, string DeliveryLocation,
    DateTime ExpectedDeliveryDate, DeliveryStatus Status, string? StatusNote,
    CallbackStatus FarmerSyncStatus, int FarmerSyncAttempts, string? LastSyncError,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeliveredAt);
