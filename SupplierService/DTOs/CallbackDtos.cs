using System.ComponentModel.DataAnnotations;

namespace SupplierService.DTOs;

// ---- Inbound (FarmerService -> SupplierService) ----

public class ReceiveSupplyRequestDto
{
    [Required] public int SourceRequestId { get; set; }
    [Required, StringLength(30)] public string ReferenceNumber { get; set; } = string.Empty;
    [Required, StringLength(150)] public string FarmerName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Region { get; set; } = string.Empty;
    [Required, StringLength(200)] public string ItemName { get; set; } = string.Empty;
    [Range(0.01, 100000000)] public decimal Quantity { get; set; }
    [StringLength(20)] public string Unit { get; set; } = "kg";
    [Required, StringLength(300)] public string DeliveryLocation { get; set; } = string.Empty;
    [Required] public DateTime? PreferredDeliveryDate { get; set; }
}

public class ReceiveOrderDto
{
    /// <summary>Id of the order in FarmerService.</summary>
    [Required] public int SourceOrderId { get; set; }

    /// <summary>The Quotation.Id this service returned when the quote was submitted (the farmer's chosen quotation).</summary>
    [Required] public int SourceQuotationId { get; set; }
}

public class CancelFromFarmerDto
{
    [StringLength(500)] public string? Reason { get; set; }
}

// ---- Inbound in FarmerService's own format (paths: /api/supply-requests/incoming, /api/orders/incoming, /api/orders/{id}/cancelled) ----

public class FarmerNewRequestDto
{
    [Required] public int SourceRequestId { get; set; }
    [Required, StringLength(30)] public string ReferenceNumber { get; set; } = string.Empty;
    public int FarmerId { get; set; }
    [Required, StringLength(150)] public string FarmerName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Region { get; set; } = string.Empty;
    [Required, StringLength(200)] public string ItemName { get; set; } = string.Empty;
    [Range(0.01, 100000000)] public decimal Quantity { get; set; }
    [Required, StringLength(300)] public string DeliveryLocation { get; set; } = string.Empty;
    [Required] public DateTime? PreferredDate { get; set; }
    public string? Notes { get; set; }
}

public class FarmerOrderDto
{
    /// <summary>Farmer's order id.</summary>
    [Required] public int OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public int SourceRequestId { get; set; }
    /// <summary>The Quotation.Id this service returned when the quote was submitted.</summary>
    [Required] public int SourceQuotationId { get; set; }
    public int SupplierId { get; set; }
}

public class FarmerOrderCancelledDto
{
    public int OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public int SourceRequestId { get; set; }
    public int SupplierId { get; set; }
    public DateTime? CancelledAt { get; set; }
}

// ---- Outbound (SupplierService -> others) ----

/// <summary>Body of POST OfficerService /api/verifications/by-request/{sourceRequestId}/quotations.</summary>
public record OfficerQuotationPayload(
    int SourceQuotationId, int SupplierId, string SupplierName, decimal UnitPrice,
    decimal StockQuantity, DateTime EstimatedDeliveryDate, string? Notes);

/// <summary>Body of POST FarmerService delivery-status update.</summary>
public record FarmerDeliveryStatusPayload(
    int SourceOrderId, int SupplierId, string SupplierName, string Status, string? Note, DateTime UpdatedAt);

public record CallbackResult(bool Success, int? StatusCode, string? Error);
