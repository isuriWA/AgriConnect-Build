namespace SupplierService.Settings;

public class FarmerServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string DeliveryStatusPath { get; set; } = "/api/orders/{sourceOrderId}/delivery-status";
    public string ApiKey { get; set; } = string.Empty;
}
