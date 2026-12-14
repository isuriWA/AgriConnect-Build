using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.IServices;
using FarmerService.Validation;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

/// <summary>The crop marketplace: farmers publish harvested crops, buyers and suppliers browse them.</summary>
public class CropListingService : ICropListingService
{
    private readonly FarmerDbContext _db;

    public CropListingService(FarmerDbContext db)
    {
        _db = db;
    }

    public async Task<CropListingResponseDto> CreateAsync(int farmerId, CreateCropListingDto dto)
    {
        var farmer = await _db.Farmers.FindAsync(farmerId)
            ?? throw new KeyNotFoundException($"Farmer {farmerId} was not found.");

        if (!farmer.IsActive)
            throw new ForbiddenException("This account has been deactivated. Contact the administrator.");

        EnsureDatesMakeSense(dto);

        var listing = new CropListing { FarmerId = farmer.Id };
        Apply(listing, dto, farmer.Region);

        _db.CropListings.Add(listing);
        await _db.SaveChangesAsync();

        return await GetByIdAsync(listing.Id, farmerId);
    }

    public async Task<IEnumerable<CropListingResponseDto>> GetMineAsync(int farmerId, ListingStatus? status)
    {
        var query = _db.CropListings.AsNoTracking().Where(c => c.FarmerId == farmerId);

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        return await ToDtosAsync(query, farmerId);
    }

    public async Task<CropListingResponseDto> GetByIdAsync(int id, int? viewerFarmerId = null)
    {
        var items = await ToDtosAsync(_db.CropListings.AsNoTracking().Where(c => c.Id == id), viewerFarmerId);
        return items.FirstOrDefault() ?? throw new KeyNotFoundException($"Crop listing {id} was not found.");
    }

    public async Task<CropListingResponseDto> UpdateAsync(int id, int farmerId, UpdateCropListingDto dto)
    {
        var listing = await LoadOwnedAsync(id, farmerId);

        if (listing.Status != ListingStatus.Active)
            throw new InvalidOperationException($"A listing that is {listing.Status} cannot be edited.");

        EnsureDatesMakeSense(dto);

        var farmer = await _db.Farmers.FindAsync(farmerId)
            ?? throw new KeyNotFoundException($"Farmer {farmerId} was not found.");

        Apply(listing, dto, farmer.Region);
        listing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return await GetByIdAsync(id, farmerId);
    }

    public async Task<CropListingResponseDto> SetStatusAsync(int id, int farmerId, ListingStatus status)
    {
        var listing = await LoadOwnedAsync(id, farmerId);

        if (listing.Status == status)
            return await GetByIdAsync(id, farmerId);

        if (listing.Status == ListingStatus.Sold)
            throw new InvalidOperationException("A sold listing cannot be changed. Create a new listing instead.");

        listing.Status = status;
        listing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await GetByIdAsync(id, farmerId);
    }

    public async Task DeleteAsync(int id, int farmerId)
    {
        var listing = await LoadOwnedAsync(id, farmerId);

        if (await _db.BuyerInquiries.AnyAsync(i => i.CropListingId == id))
            throw new InvalidOperationException(
                "This listing has inquiries and cannot be deleted. Withdraw it instead.");

        _db.CropListings.Remove(listing);
        await _db.SaveChangesAsync();
    }

    public async Task<IEnumerable<CropListingResponseDto>> BrowseAsync(
        string? cropName, string? region, decimal? minPrice, decimal? maxPrice)
    {
        var today = DateTime.UtcNow.Date;

        var query = _db.CropListings.AsNoTracking()
            .Where(c => c.Status == ListingStatus.Active
                        && c.Farmer!.IsActive
                        && (c.AvailableUntil == null || c.AvailableUntil >= today));

        if (!string.IsNullOrWhiteSpace(cropName))
        {
            var term = cropName.Trim();
            query = query.Where(c => c.CropName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(region))
        {
            var normalized = SriLankaDistricts.Normalize(region) ?? region.Trim();
            query = query.Where(c => c.Region == normalized);
        }

        if (minPrice.HasValue) query = query.Where(c => c.PricePerUnit >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(c => c.PricePerUnit <= maxPrice.Value);

        return await ToDtosAsync(query, null);
    }

    // ---------- Helpers ----------

    private static void EnsureDatesMakeSense(CreateCropListingDto dto)
    {
        if (dto.AvailableUntil.HasValue && dto.AvailableUntil.Value.Date < dto.HarvestDate.Date)
            throw new InvalidOperationException("AvailableUntil cannot be before the harvest date.");
    }

    /// <summary>Copies the editable fields. Region falls back to the farmer's own district.</summary>
    private static void Apply(CropListing listing, CreateCropListingDto dto, string farmerRegion)
    {
        listing.CropName = dto.CropName.Trim();
        listing.Variety = string.IsNullOrWhiteSpace(dto.Variety) ? null : dto.Variety.Trim();
        listing.Quantity = dto.Quantity;
        listing.Unit = dto.Unit.Trim();
        listing.PricePerUnit = dto.PricePerUnit;
        listing.HarvestDate = dto.HarvestDate;
        listing.AvailableUntil = dto.AvailableUntil;
        listing.Region = SriLankaDistricts.Normalize(dto.Region) ?? farmerRegion;
        listing.PickupLocation = string.IsNullOrWhiteSpace(dto.PickupLocation) ? null : dto.PickupLocation.Trim();
        listing.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
    }

    private async Task<CropListing> LoadOwnedAsync(int id, int farmerId)
    {
        var listing = await _db.CropListings.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Crop listing {id} was not found.");

        if (listing.FarmerId != farmerId)
            throw new ForbiddenException("This crop listing belongs to another farmer.");

        return listing;
    }

    /// <summary>Runs the query and builds the DTOs. Inquiry counts are private to the owning farmer.</summary>
    private static async Task<List<CropListingResponseDto>> ToDtosAsync(IQueryable<CropListing> query, int? viewerFarmerId)
    {
        var rows = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                Listing = c,
                FarmerName = c.Farmer!.FullName,
                Total = c.Inquiries.Count(),
                New = c.Inquiries.Count(i => i.Status == InquiryStatus.New)
            })
            .ToListAsync();

        return rows.Select(r =>
        {
            var isOwner = viewerFarmerId.HasValue && viewerFarmerId.Value == r.Listing.FarmerId;
            var c = r.Listing;
            return new CropListingResponseDto(
                c.Id, c.FarmerId, r.FarmerName, c.CropName, c.Variety, c.Quantity, c.Unit, c.PricePerUnit,
                c.HarvestDate, c.AvailableUntil, c.Region, c.PickupLocation, c.Description, c.Status, c.CreatedAt,
                isOwner ? r.Total : 0, isOwner ? r.New : 0);
        }).ToList();
    }
}
