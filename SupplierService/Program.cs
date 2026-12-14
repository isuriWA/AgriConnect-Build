using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using SupplierService.Data;
using SupplierService.IServices;
using SupplierService.Services;
using SupplierService.Settings;

var builder = WebApplication.CreateBuilder(args);

// ---------- Options ----------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<OfficerServiceOptions>(builder.Configuration.GetSection("ExternalServices:OfficerService"));
builder.Services.Configure<FarmerServiceOptions>(builder.Configuration.GetSection("ExternalServices:FarmerService"));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be set and at least 32 characters (use dotnet user-secrets).");
if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience) || jwt.ExpiryMinutes <= 0)
    throw new InvalidOperationException("Jwt:Issuer, Jwt:Audience and Jwt:ExpiryMinutes must be configured.");

// ---------- Services ----------
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<SupplierDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("SupplierDb")));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISupplierProfileService, SupplierProfileService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<ISupplyRequestService, SupplyRequestService>();
builder.Services.AddScoped<IQuotationService, QuotationService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IIntegrationService, IntegrationService>();

builder.Services.AddHttpClient<IOfficerCallbackClient, OfficerCallbackClient>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHttpClient<IFarmerCallbackClient, FarmerCallbackClient>(c => c.Timeout = TimeSpan.FromSeconds(10));

builder.Services.AddOpenApi();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------- Exception -> HTTP status mapping ----------
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (KeyNotFoundException ex) { await WriteError(context, HttpStatusCode.NotFound, ex.Message); }
    catch (ConflictException ex) { await WriteError(context, HttpStatusCode.Conflict, ex.Message); }
    catch (ForbiddenException ex) { await WriteError(context, HttpStatusCode.Forbidden, ex.Message); }
    catch (UnauthorizedAccessException ex) { await WriteError(context, HttpStatusCode.Unauthorized, ex.Message); }
    catch (BadRequestException ex) { await WriteError(context, HttpStatusCode.BadRequest, ex.Message); }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Unhandled exception");
        await WriteError(context, HttpStatusCode.InternalServerError, "An unexpected error occurred.");
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static async Task WriteError(HttpContext context, HttpStatusCode status, string message)
{
    if (context.Response.HasStarted) return;
    context.Response.Clear();
    context.Response.StatusCode = (int)status;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsync(JsonSerializer.Serialize(new { status = (int)status, error = message }));
}
