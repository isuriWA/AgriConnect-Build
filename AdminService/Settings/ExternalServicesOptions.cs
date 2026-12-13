using AdminService.Entities;

namespace AdminService.Settings;

public class ExternalServicesOptions
{
    public ExternalServiceOptions FarmerService { get; set; } = new();
    public ExternalServiceOptions OfficerService { get; set; } = new();
    public ExternalServiceOptions SupplierService { get; set; } = new();

    public ExternalServiceOptions For(PlatformService service) => service switch
    {
        PlatformService.Farmer => FarmerService,
        PlatformService.Officer => OfficerService,
        PlatformService.Supplier => SupplierService,
        _ => throw new ArgumentOutOfRangeException(nameof(service))
    };
}

public class ExternalServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string SummaryPath { get; set; } = "/api/admin/summary";
    public string UsersPath { get; set; } = "/api/admin/users";
    public string TransactionsPath { get; set; } = "/api/admin/transactions";
    public string UserStatusPath { get; set; } = "/api/admin/users/{id}/status";
}
