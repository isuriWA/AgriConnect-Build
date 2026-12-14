namespace SupplierService.Entities;

public class SupplyRequest
{
    public int Id { get; set; }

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
