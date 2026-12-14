using System.Security.Claims;
using FarmerService.DTOs;
using FarmerService.Entities;

namespace FarmerService.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetFarmerId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value;
        return int.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAccessException("A valid farmer identity is required.");
    }
}

public static class EntityDtoExtensions
{
    public static FarmerResponseDto ToDto(this Farmer farmer) =>
        new(
            farmer.Id,
            farmer.FullName,
            farmer.Nic,
            farmer.Email,
            farmer.Phone,
            farmer.Region,
            farmer.Address,
            farmer.FarmSizeAcres,
            farmer.MainCrops,
            farmer.IsActive,
            farmer.CreatedAt,
            farmer.LastLoginAt);

    public static string Shorten(this string? value, int maximumLength = 500)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return value.Length <= maximumLength
            ? value
            : value[..maximumLength];
    }
}
