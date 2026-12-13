namespace FarmerService.Entities;

/// <summary>
/// A farmer's request for agricultural supplies. It is forwarded to the Officer service for
/// verification and announced to suppliers. When the officer decides, the approved quotations
/// arrive here so the farmer can compare them and confirm an order.
/// </summary>
public class SupplyRequest
{
    public int Id { get; set; }

    /// <summary>Human-friendly code such as SR-2026-00012.</summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    public int FarmerId { get; set; }
    public Farmer? Farmer { get; set; }

    // What the farmer asked for
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string DeliveryLocation { get; set; } = string.Empty;

    /// <summary>District of the delivery location. Decides which officer and which suppliers are notified.</summary>
    public string Region { get; set; } = string.Empty;

    public DateTime PreferredDate { get; set; }
    public string? Notes { get; set; }

    public SupplyRequestStatus Status { get; set; } = SupplyRequestStatus.Submitted;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Delivery of this request to the Officer service
    public SyncStatus OfficerSyncStatus { get; set; } = SyncStatus.NotSent;
    public int OfficerSyncAttempts { get; set; }
    public DateTime? LastOfficerSyncAt { get; set; }
    public string? LastOfficerSyncError { get; set; }

    // Announcement of this request to the Supplier service
    public SyncStatus SupplierNotifyStatus { get; set; } = SyncStatus.NotSent;
    public string? LastSupplierNotifyError { get; set; }

    // The officer's decision, received through the verification-result callback
    public string? VerificationReference { get; set; }
    public string? VerificationRemarks { get; set; }
    public DateTime? VerificationDecidedAt { get; set; }
    public int? VerifiedByOfficerId { get; set; }
    public string? VerifiedByOfficerName { get; set; }

    public ICollection<ApprovedQuotation> Quotations { get; set; } = new List<ApprovedQuotation>();
    public Order? Order { get; set; }
}
