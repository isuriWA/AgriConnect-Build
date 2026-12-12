using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IFarmerCallbackClient
{
    Task<CallbackResult> SendDeliveryStatusAsync(int sourceOrderId, FarmerDeliveryStatusPayload payload, CancellationToken ct = default);
}
