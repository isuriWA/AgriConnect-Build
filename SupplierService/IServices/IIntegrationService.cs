using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IIntegrationService
{
        Task<(SupplyRequestResponseDto Request, bool Created)> ReceiveSupplyRequestAsync(ReceiveSupplyRequestDto dto);

        Task<(OrderResponseDto Order, bool Created)> ReceiveOrderAsync(ReceiveOrderDto dto);
}
