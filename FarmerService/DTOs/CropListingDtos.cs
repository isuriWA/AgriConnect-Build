using System.ComponentModel.DataAnnotations;
using FarmerService.Entities;
using FarmerService.Validation;

namespace FarmerService.DTOs;

public class CreateCropListingDto
{
    [Required, StringLength(100)]
    public string CropName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Variety { get; set; }

    [Range(0.01, 1_000_000_000)]
    public decimal Quantity { get; set; }

    /// <summary>Unit for the quantity and the price, e.g. "kg", "bag", "tonne".</summary>
    [Required, StringLength(20)]
    public string Unit { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000)]
    public decimal PricePerUnit { get; set; }

    [Required]
    public DateTime HarvestDate { get; set; }

    /// <summary>Last day the crop is on offer. Must not be before the harvest date.</summary>
    public DateTime? AvailableUntil { get; set; }

    /// <summary>District where the crop can be collected. Leave empty to use the farmer's own district.</summary>
    [StringLength(100), ValidDistrict]
    public string? Region { get; set; }

    [StringLength(300)]
    public string? PickupLocation { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }
}

public class UpdateCropListingDto : CreateCropListingDto
{
}

public class SetListingStatusDto
{
    /// <summary>Active, Sold or Withdrawn.</summary>
    public ListingStatus Status { get; set; }
}

public record CropListingResponseDto(
    int Id,
    int FarmerId,
    string FarmerName,
    string CropName,
    string? Variety,
    decimal Quantity,
    string Unit,
    decimal PricePerUnit,
    DateTime HarvestDate,
    DateTime? AvailableUntil,
    string Region,
    string? PickupLocation,
    string? Description,
    ListingStatus Status,
    DateTime CreatedAt,
    int InquiryCount,
    int NewInquiryCount);
