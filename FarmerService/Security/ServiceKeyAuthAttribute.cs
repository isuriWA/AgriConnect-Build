using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FarmerService.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ServiceKeyAuthAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expected = configuration["ServiceAuth:ApiKey"];

        if (string.IsNullOrWhiteSpace(expected) ||
            !context.HttpContext.Request.Headers.TryGetValue("X-Api-Key", out var supplied) ||
            supplied.Count == 0 ||
            !string.Equals(supplied.ToString(), expected, StringComparison.Ordinal))
        {
            context.Result = new UnauthorizedResult();
        }

        await Task.CompletedTask;
    }
}
