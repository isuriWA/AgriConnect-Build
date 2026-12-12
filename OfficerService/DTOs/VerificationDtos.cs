using System.ComponentModel.DataAnnotations;
using OfficerService.Entities;

namespace OfficerService.DTOs;

///Sent by the Farmer service when a farmer submits a supply request
public class CreateVerificationDto
{
    [Range(1, int.MaxValue)]
    public int SourceRequestId { get; set; }

    [Range(1, int.MaxValue)]
    public int FarmerId { get; set; }

    [Required, StringLength(150)]
    public string FarmerName { get; set; } = string.Empty;

    ///Region of the delivery location
    [Required, StringLength(100)]
    public string Region { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string ItemName { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000)]
    public decimal Quantity { get; set; }

    [Required, StringLength(300)]
    public string DeliveryLocation { get; set; } = string.Empty;

    [Required]
    public DateTime PreferredDate { get; set; }
}

///Sent by the Supplier service when a supplier quotes for a request
public class AddQuotationDto
{
    [Range(1, int.MaxValue)]
    public int SourceQuotationId { get; set; }

    [Range(1, int.MaxValue)]
    public int SupplierId { get; set; }

    [Required, StringLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000)]
    public decimal UnitPrice { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal StockQuantity { get; set; }

    [Required]
    public DateTime EstimatedDeliveryDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class HandoverDto
{
    [Range(1, int.MaxValue)]
    public int OfficerId { get; set; }
}

public class AddComplianceCheckDto
{
    [Range(1, int.MaxValue)]
    public int? QuotationId { get; set; }

    [Required, StringLength(300)]
    public string Criterion { get; set; } = string.Empty;

    public bool IsCompliant { get; set; }

    [StringLength(1000)]
    public string? Remarks { get; set; }
}

public class AssessQuotationDto
{
    ///Suitable, ConditionallySuitable or NotSuitable
    public SuitabilityStatus Suitability { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class DecideVerificationDto
{
    public bool Approve { get; set; }

    [StringLength(1000)]
    public string? Remarks { get; set; }
}

public record ComplianceCheckResponseDto(
    int Id,
    int? QuotationId,
    string Criterion,
    bool IsCompliant,
    string? Remarks,
    int CheckedByOfficerId,
    DateTime CheckedAt);

public record QuotationResponseDto(
    int Id,
    int SourceQuotationId,
    int SupplierId,
    string SupplierName,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal StockQuantity,
    bool StockSufficient,
    DateTime EstimatedDeliveryDate,
    bool DeliversByPreferredDate,
    string? Notes,
    DateTime SubmittedAt,
    SuitabilityStatus Suitability,
    string? SuitabilityNotes,
    DateTime? AssessedAt);

public record VerificationResponseDto(
    int Id,
    string ReferenceNumber,
    int SourceRequestId,
    int FarmerId,
    string FarmerName,
    string Region,
    string ItemName,
    decimal Quantity,
    string DeliveryLocation,
    DateTime PreferredDate,
    VerificationStatus Status,
    int? AssignedOfficerId,
    string? AssignedOfficerName,
    string? DecisionRemarks,
    DateTime SubmittedAt,
    DateTime DueDate,
    bool IsOverdue,
    DateTime? ReviewStartedAt,
    DateTime? DecidedAt,
    CallbackStatus CallbackStatus,
    int CallbackAttempts,
    string? LastCallbackError,
    IReadOnlyList<QuotationResponseDto> Quotations,
    IReadOnlyList<ComplianceCheckResponseDto> Checks);
