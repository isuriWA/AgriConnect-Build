namespace SupplierService.Entities;

/// <summary>Snapshot of a farmer's supply request pushed in by FarmerService.</summary>
public class SupplyRequest
{
    public int Id { get; set; }

    /// <summary>Id of the request in FarmerService's database (no cross-DB foreign key).</summary>
    public int SourceRequestId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;

    public string FarmerName { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "kg";
    public string DeliveryLocation { get; set; } = string.Empty;
    public DateTime PreferredDeliveryDate { get; set; }

    public SupplyRequestStatus Status { get; set; } = SupplyRequestStatus.Open;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
}
