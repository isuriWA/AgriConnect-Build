using System.Security.Claims;

namespace AdminService.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetAdminId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return int.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("The token does not contain a valid admin id.");
    }

    public static string GetAdminName(this ClaimsPrincipal user)
        => user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name) ?? "Admin";
}