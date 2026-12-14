namespace FarmerService.Entities;

/// <summary>Harvested crop a farmer offers for sale on the marketplace.</summary>
public class CropListing
{
    public int Id { get; set; }

    public int FarmerId { get; set; }
    public Farmer? Farmer { get; set; }

    public string CropName { get; set; } = string.Empty;
    public string? Variety { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Unit of Quantity and PricePerUnit, e.g. "kg", "bag", "tonne".</summary>
    public string Unit { get; set; } = string.Empty;

    public decimal PricePerUnit { get; set; }
    public DateTime HarvestDate { get; set; }
    public DateTime? AvailableUntil { get; set; }

    public string Region { get; set; } = string.Empty;
    public string? PickupLocation { get; set; }
    public string? Description { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<BuyerInquiry> Inquiries { get; set; } = new List<BuyerInquiry>();
}
