using AdminService.DTOs;
using AdminService.Entities;

namespace AdminService.Extensions;

public static class DtoExtensions
{
    public static AdminResponseDto ToDto(this AdminUser admin) => new(
        admin.Id,
        admin.FullName,
        admin.Email,
        admin.IsActive,
        admin.CreatedAt,
        admin.LastLoginAt);

    public static AuditLogResponseDto ToDto(this AuditLog log) => new(
        log.Id,
        log.AdminId,
        log.AdminName,
        log.Action,
        log.TargetService,
        log.TargetType,
        log.TargetId,
        log.Details,
        log.CreatedAt);
}
