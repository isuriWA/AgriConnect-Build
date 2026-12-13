using System.Text;
using FarmerService.Data;
using FarmerService.Entities;
using FarmerService.IServices;
using FarmerService.Services;
using FarmerService.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// CORS: lets the HTML/JS frontend (served from another origin/port) call this API from the browser.
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                 ?? new[] { "http://localhost:5500", "http://127.0.0.1:5500", "http://localhost:3000", "http://localhost:8080" })
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddOpenApi();
builder.Services.AddDbContext<FarmerDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FarmerDb")));

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<OfficerServiceOptions>(builder.Configuration.GetSection("ExternalServices:OfficerService"));
builder.Services.Configure<SupplierServiceOptions>(builder.Configuration.GetSection("ExternalServices:SupplierService"));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
          ?? throw new InvalidOperationException("Jwt configuration is missing.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<Farmer>, PasswordHasher<Farmer>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFarmerProfileService, FarmerProfileService>();
builder.Services.AddScoped<ICropListingService, CropListingService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IInquiryService, InquiryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<ISupplyRequestService, SupplyRequestService>();
builder.Services.AddHttpClient<IOfficerServiceClient, OfficerServiceClient>();
builder.Services.AddHttpClient<ISupplierServiceClient, SupplierServiceClient>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection(); // a redirect breaks CORS preflight over http in dev
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
