using System.ComponentModel.DataAnnotations;

namespace FarmerService.DTOs;

/// <summary>
/// Body the Officer service POSTs to /api/supply-requests/{sourceRequestId}/verification-result
/// when the officer approves or rejects a request. Field names match the Officer service's payload.
/// </summary>
public class VerificationResultDto
{
    [Range(1, int.MaxValue)]
    public int SourceRequestId { get; set; }

    [Required, StringLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>"Approved" or "Rejected".</summary>
    [Required]
    public string Decision { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Remarks { get; set; }

    public DateTime DecidedAt { get; set; }

    public int OfficerId { get; set; }

    [StringLength(150)]
    public string OfficerName { get; set; } = string.Empty;

    /// <summary>Empty when rejected.</summary>
    public List<ApprovedQuotationInputDto> ApprovedQuotations { get; set; } = new();
}

public class ApprovedQuotationInputDto
{
    [Range(1, int.MaxValue)]
    public int SourceQuotationId { get; set; }

    [Range(1, int.MaxValue)]
    public int SupplierId { get; set; }

    [Required, StringLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    [Range(0, 1_000_000_000)]
    public decimal UnitPrice { get; set; }

    [Range(0, 1_000_000_000_000)]
    public decimal TotalPrice { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal StockQuantity { get; set; }

    public DateTime EstimatedDeliveryDate { get; set; }

    [Required, StringLength(30)]
    public string Suitability { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? SuitabilityNotes { get; set; }
}
