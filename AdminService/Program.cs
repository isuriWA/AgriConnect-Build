using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AdminService.Data;
using AdminService.IServices;
using AdminService.Services;
using AdminService.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

//Options
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<ExternalServicesOptions>(builder.Configuration.GetSection("ExternalServices"));
builder.Services.Configure<SeedAdminOptions>(builder.Configuration.GetSection("Seed:Admin"));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be set and at least 32 characters (use dotnet user-secrets).");
if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience) || jwt.ExpiryMinutes <= 0)
    throw new InvalidOperationException("Jwt:Issuer, Jwt:Audience and Jwt:ExpiryMinutes must be configured.");

//Services
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<AdminDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("AdminDb")));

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
builder.Services.AddScoped<IAdminAccountService, AdminAccountService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<MonitoringService>();
builder.Services.AddScoped<IMonitoringService>(sp => sp.GetRequiredService<MonitoringService>());
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

builder.Services.AddHttpClient<IPlatformClient, PlatformClient>(c => c.Timeout = TimeSpan.FromSeconds(10));

builder.Services.AddOpenApi();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

//Exception 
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
    catch (ServiceUnavailableException ex) { await WriteError(context, HttpStatusCode.ServiceUnavailable, ex.Message); }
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

// Create the first admin from Seed
await AdminSeeder.SeedAsync(app.Services);

app.Run();

static async Task WriteError(HttpContext context, HttpStatusCode status, string message)
{
    if (context.Response.HasStarted) return;
    context.Response.Clear();
    context.Response.StatusCode = (int)status;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsync(JsonSerializer.Serialize(new { status = (int)status, error = message }));
}

