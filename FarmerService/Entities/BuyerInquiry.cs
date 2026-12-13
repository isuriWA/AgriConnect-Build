namespace FarmerService.Entities;

/// <summary>A buyer's or supplier's message to a farmer about a crop listing.</summary>
public class BuyerInquiry
{
    public int Id { get; set; }

    public int CropListingId { get; set; }
    public CropListing? CropListing { get; set; }

    public InquirerType InquirerType { get; set; }
    public string InquirerName { get; set; } = string.Empty;
    public string? InquirerEmail { get; set; }
    public string? InquirerPhone { get; set; }

    public string Message { get; set; } = string.Empty;

    /// <summary>Price per unit the inquirer is willing to pay, if they said.</summary>
    public decimal? OfferedPrice { get; set; }

    public InquiryStatus Status { get; set; } = InquiryStatus.New;
    public string? FarmerReply { get; set; }
    public DateTime? RepliedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
