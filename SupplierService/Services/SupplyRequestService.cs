using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class SupplyRequestService : ISupplyRequestService
{
    private readonly SupplierDbContext _db;

    public SupplyRequestService(SupplierDbContext db) => _db = db;

    public async Task<IReadOnlyList<SupplyRequestResponseDto>> ListAsync(int supplierId, SupplyRequestStatus? status, bool onlyUnquoted)
    {
        var districts = await MyDistricts(supplierId);

        var query = _db.SupplyRequests.AsNoTracking().Where(r => districts.Contains(r.Region));
        if (status.HasValue) query = query.Where(r => r.Status == status);

        var requests = await query.OrderByDescending(r => r.ReceivedAt).ToListAsync();
        var mine = await MyQuotationMap(supplierId, requests.Select(r => r.Id));

        var list = requests.Select(r => r.ToDto(mine.TryGetValue(r.Id, out var qid) ? qid : (int?)null));
        if (onlyUnquoted) list = list.Where(r => r.MyQuotationId is null);
        return list.ToList();
    }

    public async Task<SupplyRequestResponseDto> GetAsync(int supplierId, int id)
    {
        var districts = await MyDistricts(supplierId);
        var request = await _db.SupplyRequests.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && districts.Contains(r.Region))
            ?? throw new KeyNotFoundException($"Supply request {id} was not found.");

        var mine = await MyQuotationMap(supplierId, new[] { id });
        return request.ToDto(mine.TryGetValue(id, out var qid) ? qid : null);
    }

    private Task<List<string>> MyDistricts(int supplierId) =>
        _db.SupplierRegions.Where(r => r.SupplierId == supplierId).Select(r => r.District).ToListAsync();

    /// <summary>RequestId -> my active quotation id (withdrawn/cancelled ones don't count).</summary>
    private async Task<Dictionary<int, int>> MyQuotationMap(int supplierId, IEnumerable<int> requestIds)
    {
        var ids = requestIds.ToList();
        var rows = await _db.Quotations.AsNoTracking()
            .Where(q => q.SupplierId == supplierId && ids.Contains(q.SupplyRequestId)
                        && q.Status != QuotationStatus.Withdrawn && q.Status != QuotationStatus.Cancelled)
            .Select(q => new { q.SupplyRequestId, q.Id })
            .ToListAsync();
        return rows.GroupBy(x => x.SupplyRequestId).ToDictionary(g => g.Key, g => g.Max(x => x.Id));
    }
}
