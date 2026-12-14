using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IOfficerCallbackClient
{
    Task<CallbackResult> SendQuotationAsync(int sourceRequestId, OfficerQuotationPayload payload, CancellationToken ct = default);
}
