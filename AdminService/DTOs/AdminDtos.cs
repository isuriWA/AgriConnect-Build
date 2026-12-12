using System.ComponentModel.DataAnnotations;

namespace AdminService.DTOs;

public class CreateAdminDto
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(72, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    public string Password { get; set; } = string.Empty;
}

public class SetStatusDto
{
    [Required]
    public bool? IsActive { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

public record AdminResponseDto(int Id, string FullName, string Email, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);

public record AuditLogResponseDto(
    int Id, int? AdminId, string AdminName, string Action, string TargetService, string TargetType,
    string? TargetId, string? Details, DateTime CreatedAt);
