using System.Security.Claims;
using System.Text;
using AdminService.Data;
using AdminService.DTOs;
using AdminService.Entities;
using AdminService.Extensions;
using AdminService.IServices;
using AdminService.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AdminService.Services;

public class AuthService : IAuthService
{
    private readonly AdminDbContext _db;
    private readonly JwtOptions _jwt;

    public AuthService(AdminDbContext db, IOptions<JwtOptions> jwt)
    {
        _db = db;
        _jwt = jwt.Value;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var admin = await _db.Admins.FirstOrDefaultAsync(a => a.Email == email);

        if (admin is null || !BCrypt.Net.BCrypt.Verify(dto.Password, admin.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!admin.IsActive)
            throw new ForbiddenException("This account has been deactivated.");

        admin.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return BuildResponse(admin);
    }

    public async Task ChangePasswordAsync(int adminId, ChangePasswordDto dto)
    {
        var admin = await _db.Admins.FindAsync(adminId)
            ?? throw new KeyNotFoundException($"Admin {adminId} was not found.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, admin.PasswordHash))
            throw new BadRequestException("The current password is incorrect.");

        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _db.SaveChangesAsync();
    }

    private AuthResponseDto BuildResponse(AdminUser admin)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", admin.Id.ToString()),
                new Claim("email", admin.Email),
                new Claim("name", admin.FullName),
                new Claim("role", "Admin")
            }),
            Expires = expires,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return new AuthResponseDto(token, expires, admin.ToDto());
    }
}
