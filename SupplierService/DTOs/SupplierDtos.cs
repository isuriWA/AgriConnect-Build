using System.ComponentModel.DataAnnotations;

namespace SupplierService.DTOs;

public record SupplierResponseDto(
    int Id, string CompanyName, string ContactName, string Email, string Phone, string Address,
    IReadOnlyList<string> Districts, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);

public class UpdateSupplierDto
{
    [Required, StringLength(150)]
    public string CompanyName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ContactName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;
}

public class UpdateDistrictsDto
{
    [Required, MinLength(1)]
    public List<string> Districts { get; set; } = new();
}
