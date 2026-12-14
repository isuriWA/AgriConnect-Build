using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IIntegrationService
{
    /// <summary>Stores a farmer's supply request. Returns the request and whether it was newly created (idempotent on SourceRequestId).</summary>
    Task<(SupplyRequestResponseDto Request, bool Created)> ReceiveSupplyRequestAsync(ReceiveSupplyRequestDto dto);

    /// <summary>Confirms the farmer's order against a quotation and deducts stock.</summary>
    Task<(OrderResponseDto Order, bool Created)> ReceiveOrderAsync(ReceiveOrderDto dto);
}
