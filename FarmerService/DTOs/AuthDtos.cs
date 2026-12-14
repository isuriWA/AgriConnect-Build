using System.ComponentModel.DataAnnotations;
using FarmerService.Validation;

namespace FarmerService.DTOs;

public class RegisterFarmerDto
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Old format (9 digits + V or X) or new format (12 digits).</summary>
    [Required, RegularExpression(@"^(\d{9}[VvXx]|\d{12})$", ErrorMessage = "NIC must be 9 digits followed by V or X, or 12 digits.")]
    public string Nic { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>District of the farm, e.g. "Gampaha". See GET /api/regions for the allowed values.</summary>
    [Required, StringLength(100), ValidDistrict]
    public string Region { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal FarmSizeAcres { get; set; }

    /// <summary>Optional, e.g. "Paddy, Vegetables".</summary>
    [StringLength(300)]
    public string? MainCrops { get; set; }

    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

/// <summary>Returned by register and login. Send the token as "Authorization: Bearer {token}".</summary>
public record AuthResponseDto(string Token, DateTime ExpiresAt, FarmerResponseDto Farmer);
