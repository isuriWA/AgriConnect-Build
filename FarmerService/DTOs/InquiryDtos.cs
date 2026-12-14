using System.ComponentModel.DataAnnotations;
using FarmerService.Entities;

namespace FarmerService.DTOs;

/// <summary>A buyer or supplier contacts a farmer about a listing. At least an email or a phone number is needed.</summary>
public class CreateInquiryDto
{
    public InquirerType InquirerType { get; set; } = InquirerType.Buyer;

    [Required, StringLength(150)]
    public string InquirerName { get; set; } = string.Empty;

    [EmailAddress, StringLength(150)]
    public string? InquirerEmail { get; set; }

    [Phone, StringLength(20)]
    public string? InquirerPhone { get; set; }

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000)]
    public decimal? OfferedPrice { get; set; }
}

public class ReplyInquiryDto
{
    [Required, StringLength(2000)]
    public string Reply { get; set; } = string.Empty;
}

public record InquiryResponseDto(
    int Id,
    int CropListingId,
    string CropName,
    InquirerType InquirerType,
    string InquirerName,
    string? InquirerEmail,
    string? InquirerPhone,
    string Message,
    decimal? OfferedPrice,
    InquiryStatus Status,
    string? FarmerReply,
    DateTime? RepliedAt,
    DateTime CreatedAt);
