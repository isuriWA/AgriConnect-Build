using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IInventoryService
{
    Task<IReadOnlyList<InventoryItemResponseDto>> ListAsync(int supplierId, bool? lowStockOnly, string? search);
    Task<InventoryItemResponseDto> GetAsync(int supplierId, int id);
    Task<InventoryItemResponseDto> CreateAsync(int supplierId, CreateInventoryItemDto dto);
    Task<InventoryItemResponseDto> UpdateAsync(int supplierId, int id, UpdateInventoryItemDto dto);
    Task<InventoryItemResponseDto> AdjustStockAsync(int supplierId, int id, StockAdjustmentDto dto);
    Task<IReadOnlyList<StockMovementResponseDto>> MovementsAsync(int supplierId, int id);
}
