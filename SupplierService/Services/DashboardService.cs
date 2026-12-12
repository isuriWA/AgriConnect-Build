using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class DashboardService : IDashboardService
{
    private readonly SupplierDbContext _db;

    public DashboardService(SupplierDbContext db) => _db = db;

    public async Task<SupplierDashboardDto> GetAsync(int supplierId)
    {
        var districts = await _db.SupplierRegions.Where(r => r.SupplierId == supplierId)
            .Select(r => r.District).ToListAsync();

        var openRequests = _db.SupplyRequests.Where(r => districts.Contains(r.Region) && r.Status == SupplyRequestStatus.Open);
        var openCount = await openRequests.CountAsync();
        var notQuoted = await openRequests.CountAsync(r => !_db.Quotations.Any(q =>
            q.SupplyRequestId == r.Id && q.SupplierId == supplierId &&
            q.Status != QuotationStatus.Withdrawn && q.Status != QuotationStatus.Cancelled));

        var quoteCounts = await _db.Quotations.Where(q => q.SupplierId == supplierId)
            .GroupBy(q => q.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var orderCounts = await _db.Orders.Where(o => o.SupplierId == supplierId)
            .GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

        var quotationsByStatus = Enum.GetValues<QuotationStatus>()
            .ToDictionary(s => s.ToString(), s => quoteCounts.FirstOrDefault(c => c.Key == s)?.Count ?? 0);
        var ordersByStatus = Enum.GetValues<DeliveryStatus>()
            .ToDictionary(s => s.ToString(), s => orderCounts.FirstOrDefault(c => c.Key == s)?.Count ?? 0);

        var items = _db.InventoryItems.Where(i => i.SupplierId == supplierId && i.IsActive);
        var activeItems = await items.CountAsync();
        var lowItems = await items.Where(i => i.QuantityInStock <= i.ReorderLevel)
            .OrderBy(i => i.QuantityInStock).Take(10).ToListAsync();
        var lowCount = await items.CountAsync(i => i.QuantityInStock <= i.ReorderLevel);
        var stockValue = await items.SumAsync(i => (decimal?)(i.QuantityInStock * i.UnitPrice)) ?? 0m;

        var revenue = await _db.Orders.Where(o => o.SupplierId == supplierId && o.Status == DeliveryStatus.Delivered)
            .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m;

        var failedOfficer = await _db.Quotations.CountAsync(q => q.SupplierId == supplierId
            && q.Status == QuotationStatus.Submitted && q.OfficerSyncStatus == CallbackStatus.Failed);
        var failedFarmer = await _db.Orders.CountAsync(o => o.SupplierId == supplierId
            && o.FarmerSyncStatus == CallbackStatus.Failed);

        var recent = await _db.Orders.AsNoTracking().Where(o => o.SupplierId == supplierId)
            .OrderByDescending(o => o.CreatedAt).Take(5).ToListAsync();

        return new SupplierDashboardDto(
            openCount, notQuoted, quotationsByStatus, ordersByStatus, activeItems, lowCount,
            stockValue, revenue, failedOfficer, failedFarmer,
            recent.Select(o => o.ToDto()).ToList(),
            lowItems.Select(i => i.ToDto()).ToList());
    }
}
