using Microsoft.EntityFrameworkCore;
using SupplierService.Constants;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class SupplierProfileService : ISupplierProfileService
{
    private readonly SupplierDbContext _db;

    public SupplierProfileService(SupplierDbContext db) => _db = db;

    public async Task<SupplierResponseDto> GetAsync(int supplierId) => (await Load(supplierId)).ToDto();

    public async Task<SupplierResponseDto> UpdateAsync(int supplierId, UpdateSupplierDto dto)
    {
        var supplier = await Load(supplierId);
        supplier.CompanyName = dto.CompanyName.Trim();
        supplier.ContactName = dto.ContactName.Trim();
        supplier.Phone = dto.Phone.Trim();
        supplier.Address = dto.Address.Trim();
        await _db.SaveChangesAsync();
        return supplier.ToDto();
    }

    public async Task<SupplierResponseDto> UpdateDistrictsAsync(int supplierId, UpdateDistrictsDto dto)
    {
        var supplier = await Load(supplierId);
        var wanted = SriLankaDistricts.Normalize(dto.Districts);

        var toRemove = supplier.Regions.Where(r => !wanted.Contains(r.District)).ToList();
        _db.SupplierRegions.RemoveRange(toRemove);

        foreach (var d in wanted.Where(d => supplier.Regions.All(r => r.District != d)))
            supplier.Regions.Add(new SupplierRegion { District = d });

        await _db.SaveChangesAsync();
        return supplier.ToDto();
    }

    private async Task<Supplier> Load(int supplierId) =>
        await _db.Suppliers.Include(s => s.Regions).FirstOrDefaultAsync(s => s.Id == supplierId)
        ?? throw new KeyNotFoundException($"Supplier {supplierId} was not found.");
}
