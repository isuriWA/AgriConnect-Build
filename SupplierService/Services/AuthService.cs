using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SupplierService.Constants;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;
using SupplierService.Settings;

namespace SupplierService.Services;

public class AuthService : IAuthService
{
    private readonly SupplierDbContext _db;
    private readonly JwtOptions _jwt;

    public AuthService(SupplierDbContext db, IOptions<JwtOptions> jwt)
    {
        _db = db;
        _jwt = jwt.Value;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterSupplierDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.Suppliers.AnyAsync(s => s.Email == email))
            throw new ConflictException("A supplier with this email already exists.");

        var districts = SriLankaDistricts.Normalize(dto.Districts);

        var supplier = new Supplier
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactName = dto.ContactName.Trim(),
            Email = email,
            Phone = dto.Phone.Trim(),
            Address = dto.Address.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            LastLoginAt = DateTime.UtcNow,
            Regions = districts.Select(d => new SupplierRegion { District = d }).ToList()
        };

        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync();

        return BuildResponse(supplier);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var supplier = await _db.Suppliers.Include(s => s.Regions).FirstOrDefaultAsync(s => s.Email == email);

        // Same message for "no such email" and "wrong password" so accounts can't be probed.
        if (supplier is null || !BCrypt.Net.BCrypt.Verify(dto.Password, supplier.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!supplier.IsActive)
            throw new ForbiddenException("This account has been deactivated. Contact the administrator.");

        supplier.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return BuildResponse(supplier);
    }

    public async Task ChangePasswordAsync(int supplierId, ChangePasswordDto dto)
    {
        var supplier = await _db.Suppliers.FindAsync(supplierId)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} was not found.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, supplier.PasswordHash))
            throw new BadRequestException("The current password is incorrect.");

        supplier.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _db.SaveChangesAsync();
    }

    private AuthResponseDto BuildResponse(Supplier supplier)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", supplier.Id.ToString()),
                new Claim("email", supplier.Email),
                new Claim("name", supplier.CompanyName),
                new Claim("role", "Supplier")
            }),
            Expires = expires,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return new AuthResponseDto(token, expires, supplier.ToDto());
    }
}
