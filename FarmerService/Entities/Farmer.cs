namespace FarmerService.Entities;

/// <summary>A registered farmer account.</summary>
public class Farmer
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;

    /// <summary>National Identity Card number (old 9 digits + V/X, or new 12 digits).</summary>
    public string Nic { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    /// <summary>District the farm is in. Used as the default region for supply requests and crop listings.</summary>
    public string Region { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;
    public decimal FarmSizeAcres { get; set; }

    /// <summary>Free text, e.g. "Paddy, Vegetables".</summary>
    public string? MainCrops { get; set; }

    /// <summary>Salted hash made by ASP.NET Core's PasswordHasher. The password itself is never stored.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<SupplyRequest> SupplyRequests { get; set; } = new List<SupplyRequest>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<CropListing> CropListings { get; set; } = new List<CropListing>();
}
