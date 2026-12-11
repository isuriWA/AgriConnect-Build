using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace OfficerService.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ServiceKeyAuthAttribute : Attribute, IAsyncActionFilter
{
    public const string HeaderName = "X-Api-Key";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expected = configuration["ServiceAuth:ApiKey"];

        if (string.IsNullOrWhiteSpace(expected))
        {
            context.Result = new ObjectResult(new { error = "ServiceAuth:ApiKey is not configured on the Officer service." })
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
            return;
        }

        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();

        var valid = !string.IsNullOrEmpty(provided) &&
                    CryptographicOperations.FixedTimeEquals(
                        Encoding.UTF8.GetBytes(provided),
                        Encoding.UTF8.GetBytes(expected));

        if (!valid)
        {
            context.Result = new UnauthorizedObjectResult(new { error = $"A valid {HeaderName} header is required." });
            return;
        }

        await next();
    }
}
