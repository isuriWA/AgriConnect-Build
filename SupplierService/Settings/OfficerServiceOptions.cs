namespace SupplierService.Settings;

public class OfficerServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string QuotationPath { get; set; } = "/api/verifications/by-request/{sourceRequestId}/quotations";
    public string ApiKey { get; set; } = string.Empty;
}
