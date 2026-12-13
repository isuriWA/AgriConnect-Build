using System.ComponentModel.DataAnnotations;
using FarmerService.Entities;

namespace FarmerService.DTOs;

/// <summary>The farmer's choice among the approved quotations of an approved supply request.</summary>
public class ConfirmOrderDto
{
    /// <summary>The "id" of one entry in the request's quotations list (not the supplier's own id).</summary>
    [Range(1, int.MaxValue)]
    public int ApprovedQuotationId { get; set; }

    [StringLength(500)]
    public string? DeliveryInstructions { get; set; }
}

/// <summary>Sent by the Supplier service to report delivery progress.</summary>
public class UpdateDeliveryStatusDto
{
    /// <summary>InTransit or Delivered.</summary>
    public OrderStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>When it was delivered. Defaults to now.</summary>
    public DateTime? DeliveredAt { get; set; }
}

public record OrderResponseDto(
    int Id,
    string OrderNumber,
    int SupplyRequestId,
    string SupplyRequestReference,
    int FarmerId,
    string FarmerName,
    int SupplierId,
    string SupplierName,
    string ItemName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string DeliveryLocation,
    DateTime ExpectedDeliveryDate,
    string? DeliveryInstructions,
    OrderStatus Status,
    DateTime ConfirmedAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt,
    string? DeliveryNotes,
    SyncStatus SupplierSyncStatus,
    int SupplierSyncAttempts,
    string? LastSupplierSyncError);
