namespace FarmerService.Settings;

public sealed class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 120;
}

public sealed class OfficerServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ForwardPath { get; set; } = string.Empty;
    public string StatusPath { get; set; } = string.Empty;
    public string RecommendationsPath { get; set; } = string.Empty;
}

public sealed class SupplierServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string NewRequestPath { get; set; } = string.Empty;
    public string OrderConfirmedPath { get; set; } = string.Empty;
    public string OrderCancelledPath { get; set; } = string.Empty;
}
