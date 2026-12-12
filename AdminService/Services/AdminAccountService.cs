using AdminService.Data;
using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

public class AdminAccountService : IAdminAccountService
{
    private readonly AdminDbContext _db;
    private readonly IAuditService _audit;

    public AdminAccountService(AdminDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<AdminResponseDto> GetAsync(int adminId) =>
        ToResponseDto(await _db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.Id == adminId)
            ?? throw new KeyNotFoundException($"Admin {adminId} was not found."));

    public async Task<IReadOnlyList<AdminResponseDto>> ListAsync()
    {
        var admins = await _db.Admins.AsNoTracking().OrderBy(a => a.FullName).ToListAsync();
        return admins.Select(ToResponseDto).ToList();
    }

    public async Task<AdminResponseDto> CreateAsync(int actingAdminId, string actingAdminName, CreateAdminDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.Admins.AnyAsync(a => a.Email == email))
            throw new ConflictException("An admin with this email already exists.");

        var admin = new AdminUser
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };
        _db.Admins.Add(admin);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(actingAdminId, actingAdminName, "CreateAdmin", "Admin", "Admin",
            admin.Id.ToString(), $"Created admin {admin.Email}");
        return ToResponseDto(admin);
    }

    public async Task<AdminResponseDto> SetStatusAsync(int actingAdminId, string actingAdminName, int targetId, bool isActive)
    {
        var admin = await _db.Admins.FindAsync(targetId)
            ?? throw new KeyNotFoundException($"Admin {targetId} was not found.");

        if (!isActive)
        {
            if (admin.Id == actingAdminId)
                throw new ConflictException("You cannot deactivate your own account.");
            if (admin.IsActive && !await _db.Admins.AnyAsync(a => a.Id != admin.Id && a.IsActive))
                throw new ConflictException("At least one active admin must remain.");
        }

        admin.IsActive = isActive;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(actingAdminId, actingAdminName, isActive ? "ActivateAdmin" : "DeactivateAdmin",
            "Admin", "Admin", admin.Id.ToString(), admin.Email);
        return ToResponseDto(admin);
    }

    private static AdminResponseDto ToResponseDto(AdminUser admin) => new(
        admin.Id,
        admin.FullName,
        admin.Email,
        admin.IsActive,
        admin.CreatedAt,
        admin.LastLoginAt);
}
