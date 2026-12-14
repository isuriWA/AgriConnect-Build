using System.ComponentModel.DataAnnotations;

namespace FarmerService.Validation;

public static class SriLankaDistricts
{
    public static IReadOnlyList<string> All { get; } = new[]
    {
        "Ampara", "Anuradhapura", "Badulla", "Batticaloa", "Colombo", "Galle",
        "Gampaha", "Hambantota", "Jaffna", "Kalutara", "Kandy", "Kegalle",
        "Kilinochchi", "Kurunegala", "Mannar", "Matale", "Matara", "Monaragala",
        "Mullaitivu", "Nuwara Eliya", "Polonnaruwa", "Puttalam", "Ratnapura",
        "Trincomalee", "Vavuniya"
    };

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return All.FirstOrDefault(district =>
            string.Equals(district, value.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class ValidDistrictAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var district = value as string;
        return SriLankaDistricts.Normalize(district) is null
            ? new ValidationResult("Region must be one of the 25 districts of Sri Lanka.")
            : ValidationResult.Success;
    }
}
