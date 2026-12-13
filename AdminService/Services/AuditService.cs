using AdminService.Data;
using AdminService.DTOs;
using AdminService.Entities;
using AdminService.Extensions;
using AdminService.IServices;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

public class AuditService : IAuditService
{
    private readonly AdminDbContext _db;

    public AuditService(AdminDbContext db) => _db = db;

    public async Task LogAsync(int? adminId, string adminName, string action, string targetService,
        string targetType, string? targetId, string? details)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            AdminId = adminId,
            AdminName = adminName,
            Action = action,
            TargetService = targetService,
            TargetType = targetType,
            TargetId = targetId,
            Details = details is { Length: > 1000 } ? details[..1000] : details
        });
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AuditLogResponseDto>> ListAsync(
        string? action, string? targetService, DateTime? from, DateTime? to, int limit)
    {
        limit = Math.Clamp(limit, 1, 500);
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(l => l.Action == action);
        if (!string.IsNullOrWhiteSpace(targetService)) query = query.Where(l => l.TargetService == targetService);
        if (from.HasValue) query = query.Where(l => l.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(l => l.CreatedAt <= to.Value);

        var logs = await query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id).Take(limit).ToListAsync();
        return logs.Select(l => l.ToDto()).ToList();
    }
}
