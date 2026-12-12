using System.Security.Claims;

namespace SupplierService.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetSupplierId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return int.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("The token does not contain a valid supplier id.");
    }
}
