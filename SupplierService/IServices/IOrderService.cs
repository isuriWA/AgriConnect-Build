using SupplierService.DTOs;
using SupplierService.Entities;

namespace SupplierService.IServices;

public interface IOrderService
{
    Task<IReadOnlyList<OrderResponseDto>> ListAsync(int supplierId, DeliveryStatus? status);
    Task<OrderResponseDto> GetAsync(int supplierId, int id);
    Task<OrderResponseDto> UpdateStatusAsync(int supplierId, int id, UpdateDeliveryStatusDto dto);
    Task<OrderResponseDto> CancelAsync(int supplierId, int id, CancelOrderDto dto);
    Task<OrderResponseDto> ResendAsync(int supplierId, int id);

    /// <summary>Farmer cancelled the order: restock and mark cancelled without calling the farmer back.</summary>
    Task<OrderResponseDto> CancelFromFarmerAsync(int sourceOrderId, string? reason);
}
