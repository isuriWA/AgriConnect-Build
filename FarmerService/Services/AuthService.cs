using System.Security.Claims;
using System.Text;
using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Settings;
using FarmerService.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FarmerService.Services;

public class AuthService : IAuthService
{
    private readonly FarmerDbContext _db;
    private readonly IPasswordHasher<Farmer> _hasher;
    private readonly JwtOptions _jwt;

    public AuthService(FarmerDbContext db, IPasswordHasher<Farmer> hasher, IOptions<JwtOptions> jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt.Value;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterFarmerDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var nic = dto.Nic.Trim().ToUpperInvariant();

        if (await _db.Farmers.AnyAsync(f => f.Email == email))
            throw new ConflictException("A farmer with this email already exists.");

        if (await _db.Farmers.AnyAsync(f => f.Nic == nic))
            throw new ConflictException("A farmer with this NIC already exists.");

        var farmer = new Farmer
        {
            FullName = dto.FullName.Trim(),
            Nic = nic,
            Email = email,
            Phone = dto.Phone.Trim(),
            // Stored with the official spelling so it matches the Officer service's regions.
            Region = SriLankaDistricts.Normalize(dto.Region)
                     ?? throw new InvalidOperationException("Region must be one of the districts of Sri Lanka."),
            Address = dto.Address.Trim(),
            FarmSizeAcres = dto.FarmSizeAcres,
            MainCrops = string.IsNullOrWhiteSpace(dto.MainCrops) ? null : dto.MainCrops.Trim(),
            LastLoginAt = DateTime.UtcNow
        };
        farmer.PasswordHash = _hasher.HashPassword(farmer, dto.Password);

        _db.Farmers.Add(farmer);
        await _db.SaveChangesAsync();

        return BuildResponse(farmer);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var farmer = await _db.Farmers.FirstOrDefaultAsync(f => f.Email == email);

        // Same message for "no such email" and "wrong password" so accounts can't be probed.
        const string invalid = "Invalid email or password.";
        if (farmer is null)
            throw new UnauthorizedAccessException(invalid);

        var result = _hasher.VerifyHashedPassword(farmer, farmer.PasswordHash, dto.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException(invalid);

        if (!farmer.IsActive)
            throw new ForbiddenException("This account has been deactivated. Contact the administrator.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            farmer.PasswordHash = _hasher.HashPassword(farmer, dto.Password);

        farmer.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return BuildResponse(farmer);
    }

    public async Task ChangePasswordAsync(int farmerId, ChangePasswordDto dto)
    {
        var farmer = await _db.Farmers.FindAsync(farmerId)
            ?? throw new KeyNotFoundException($"Farmer {farmerId} was not found.");

        var result = _hasher.VerifyHashedPassword(farmer, farmer.PasswordHash, dto.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
            throw new InvalidOperationException("The current password is incorrect.");

        farmer.PasswordHash = _hasher.HashPassword(farmer, dto.NewPassword);
        await _db.SaveChangesAsync();
    }

    private AuthResponseDto BuildResponse(Farmer farmer)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", farmer.Id.ToString()),
                new Claim("email", farmer.Email),
                new Claim("name", farmer.FullName),
                new Claim("role", "Farmer")
            }),
            Expires = expires,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AuthResponseDto(token, expires, farmer.ToDto());
    }
}
