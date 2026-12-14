using System.ComponentModel.DataAnnotations;

namespace SupplierService.DTOs;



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
        [Required] public int SourceOrderId { get; set; }

        [Required] public int SourceQuotationId { get; set; }
}

public class CancelFromFarmerDto
{
    [StringLength(500)] public string? Reason { get; set; }
}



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
        [Required] public int OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public int SourceRequestId { get; set; }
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



public record OfficerQuotationPayload(
    int SourceQuotationId, int SupplierId, string SupplierName, decimal UnitPrice,
    decimal StockQuantity, DateTime EstimatedDeliveryDate, string? Notes);

public record FarmerDeliveryStatusPayload(
    int SourceOrderId, int SupplierId, string SupplierName, string Status, string? Note, DateTime UpdatedAt);

public record CallbackResult(bool Success, int? StatusCode, string? Error);
