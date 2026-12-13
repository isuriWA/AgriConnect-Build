using System.ComponentModel.DataAnnotations;
using FarmerService.Validation;

namespace FarmerService.DTOs;

public class UpdateFarmerDto
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(100), ValidDistrict]
    public string Region { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal FarmSizeAcres { get; set; }

    [StringLength(300)]
    public string? MainCrops { get; set; }
}

/// <summary>Used by the Admin service to activate or deactivate a farmer account.</summary>
public class SetFarmerStatusDto
{
    public bool IsActive { get; set; }
}

public record FarmerResponseDto(
    int Id,
    string FullName,
    string Nic,
    string Email,
    string Phone,
    string Region,
    string Address,
    decimal FarmSizeAcres,
    string? MainCrops,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt);
