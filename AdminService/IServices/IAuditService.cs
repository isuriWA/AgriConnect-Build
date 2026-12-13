using AdminService.DTOs;

namespace AdminService.IServices;

public interface IAuditService
{
    Task LogAsync(int? adminId, string adminName, string action, string targetService,
        string targetType, string? targetId, string? details);

    Task<IReadOnlyList<AuditLogResponseDto>> ListAsync(string? action, string? targetService, DateTime? from, DateTime? to, int limit);
}
