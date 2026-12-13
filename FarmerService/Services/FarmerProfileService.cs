using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Validation;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class FarmerProfileService : IFarmerProfileService
{
    private readonly FarmerDbContext _db;

    public FarmerProfileService(FarmerDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<FarmerResponseDto>> GetAllAsync(string? region, bool? isActive, string? search)
    {
        var query = _db.Farmers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(region))
        {
            var normalized = SriLankaDistricts.Normalize(region) ?? region.Trim();
            query = query.Where(f => f.Region == normalized);
        }

        if (isActive.HasValue)
            query = query.Where(f => f.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(f => f.FullName.Contains(term) || f.Email.Contains(term) || f.Nic.Contains(term));
        }

        var farmers = await query.OrderBy(f => f.FullName).ToListAsync();
        return farmers.Select(f => f.ToDto());
    }

    public async Task<FarmerResponseDto> GetByIdAsync(int id)
    {
        var farmer = await _db.Farmers.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id)
            ?? throw new KeyNotFoundException($"Farmer {id} was not found.");
        return farmer.ToDto();
    }

    public async Task<FarmerResponseDto> UpdateAsync(int id, int currentFarmerId, UpdateFarmerDto dto)
    {
        if (id != currentFarmerId)
            throw new ForbiddenException("You can only edit your own profile.");

        var farmer = await _db.Farmers.FindAsync(id)
            ?? throw new KeyNotFoundException($"Farmer {id} was not found.");

        farmer.FullName = dto.FullName.Trim();
        farmer.Phone = dto.Phone.Trim();
        farmer.Region = SriLankaDistricts.Normalize(dto.Region)
                        ?? throw new InvalidOperationException("Region must be one of the districts of Sri Lanka.");
        farmer.Address = dto.Address.Trim();
        farmer.FarmSizeAcres = dto.FarmSizeAcres;
        farmer.MainCrops = string.IsNullOrWhiteSpace(dto.MainCrops) ? null : dto.MainCrops.Trim();

        await _db.SaveChangesAsync();
        return farmer.ToDto();
    }

    public async Task<FarmerResponseDto> SetActiveAsync(int id, bool isActive)
    {
        var farmer = await _db.Farmers.FindAsync(id)
            ?? throw new KeyNotFoundException($"Farmer {id} was not found.");

        farmer.IsActive = isActive;
        await _db.SaveChangesAsync();
        return farmer.ToDto();
    }
}
