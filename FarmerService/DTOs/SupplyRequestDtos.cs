using System.ComponentModel.DataAnnotations;
using FarmerService.Entities;
using FarmerService.Validation;

namespace FarmerService.DTOs;

/// <summary>A farmer submits a request for agricultural supplies.</summary>
public class CreateSupplyRequestDto
{
    /// <summary>What is needed, including the unit, e.g. "Urea fertilizer (50 kg bags)".</summary>
    [Required, StringLength(200)]
    public string ItemName { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000)]
    public decimal Quantity { get; set; }

    [Required, StringLength(300)]
    public string DeliveryLocation { get; set; } = string.Empty;

    /// <summary>District of the delivery location. Leave empty to use the farmer's own district.</summary>
    [StringLength(100), ValidDistrict]
    public string? Region { get; set; }

    /// <summary>Must not be in the past.</summary>
    [Required]
    public DateTime PreferredDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

/// <summary>Same fields as a new request. Only allowed before the request reaches the Officer service.</summary>
public class UpdateSupplyRequestDto : CreateSupplyRequestDto
{
}

/// <summary>A quotation the officer found suitable. Use its Id when confirming the order.</summary>
public record ApprovedQuotationDto(
    int Id,
    int SourceQuotationId,
    int SupplierId,
    string SupplierName,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal StockQuantity,
    DateTime EstimatedDeliveryDate,
    bool DeliversByPreferredDate,
    string Suitability,
    string? SuitabilityNotes,
    bool IsSelected);

public record SupplyRequestResponseDto(
    int Id,
    string ReferenceNumber,
    int FarmerId,
    string FarmerName,
    string ItemName,
    decimal Quantity,
    string DeliveryLocation,
    string Region,
    DateTime PreferredDate,
    string? Notes,
    SupplyRequestStatus Status,
    DateTime CreatedAt,
    SyncStatus OfficerSyncStatus,
    int OfficerSyncAttempts,
    string? LastOfficerSyncError,
    SyncStatus SupplierNotifyStatus,
    string? VerificationReference,
    string? VerificationRemarks,
    DateTime? VerificationDecidedAt,
    string? VerifiedByOfficerName,
    int? OrderId,
    IReadOnlyList<ApprovedQuotationDto> Quotations);

/// <summary>What a supplier needs to see to quote for a request. Returned to the Supplier service.</summary>
public record OpenSupplyRequestDto(
    int Id,
    string ReferenceNumber,
    int FarmerId,
    string FarmerName,
    string ItemName,
    decimal Quantity,
    string DeliveryLocation,
    string Region,
    DateTime PreferredDate,
    string? Notes,
    DateTime CreatedAt);
