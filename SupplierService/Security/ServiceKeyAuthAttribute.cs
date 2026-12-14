using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SupplierService.Security;

/// <summary>Protects server-to-server endpoints. Caller must send the shared key in the X-Api-Key header.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ServiceKeyAuthAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expected = config["SupplierService:ServiceKey"];

        if (string.IsNullOrWhiteSpace(expected))
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<ServiceKeyAuthAttribute>>()
                .LogError("SupplierService:ServiceKey is not configured.");
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
            return Task.CompletedTask;
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var provided) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(provided.ToString()), Encoding.UTF8.GetBytes(expected)))
        {
            context.Result = new UnauthorizedResult();
        }

        return Task.CompletedTask;
    }
}
