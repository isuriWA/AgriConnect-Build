using FarmerService.DTOs;
using FarmerService.Entities;

namespace FarmerService.IServices;

public interface IOrderService
{
    // ----- Farmer screens -----
    Task<OrderResponseDto> ConfirmAsync(int farmerId, int supplyRequestId, ConfirmOrderDto dto);
    Task<IEnumerable<OrderResponseDto>> GetAllAsync(int farmerId, OrderStatus? status);
    Task<OrderResponseDto> GetByIdAsync(int id, int farmerId);

    /// <summary>Only while the supplier has not started delivery.</summary>
    Task<OrderResponseDto> CancelAsync(int id, int farmerId);

    /// <summary>Retry telling the Supplier service about the order after a failed delivery.</summary>
    Task<OrderResponseDto> ResendToSupplierAsync(int id, int farmerId);

    // ----- Called by the Supplier service (X-Api-Key) -----
    Task<OrderResponseDto> UpdateDeliveryStatusAsync(int id, UpdateDeliveryStatusDto dto);
}
