using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class InventoryService : IInventoryService
{
    private readonly SupplierDbContext _db;

    public InventoryService(SupplierDbContext db) => _db = db;

    public async Task<IReadOnlyList<InventoryItemResponseDto>> ListAsync(int supplierId, bool? lowStockOnly, string? search)
    {
        var query = _db.InventoryItems.AsNoTracking().Where(i => i.SupplierId == supplierId);

        if (lowStockOnly == true)
            query = query.Where(i => i.QuantityInStock <= i.ReorderLevel);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(i => i.Name.Contains(term) || i.Category.Contains(term));
        }

        var items = await query.OrderBy(i => i.Name).ToListAsync();
        return items.Select(i => i.ToDto()).ToList();
    }

    public async Task<InventoryItemResponseDto> GetAsync(int supplierId, int id) => (await Load(supplierId, id)).ToDto();

    public async Task<InventoryItemResponseDto> CreateAsync(int supplierId, CreateInventoryItemDto dto)
    {
        var name = dto.Name.Trim();
        if (await _db.InventoryItems.AnyAsync(i => i.SupplierId == supplierId && i.Name == name))
            throw new ConflictException($"You already have an inventory item named '{name}'.");

        var item = new InventoryItem
        {
            SupplierId = supplierId,
            Name = name,
            Category = dto.Category.Trim(),
            Unit = dto.Unit.Trim(),
            UnitPrice = dto.UnitPrice,
            ReorderLevel = dto.ReorderLevel
        };
        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync();

        if (dto.QuantityInStock > 0)
        {
            StockHelper.Apply(_db, item, dto.QuantityInStock, StockMovementType.Restock, "Opening stock");
            await _db.SaveChangesAsync();
        }

        return item.ToDto();
    }

    public async Task<InventoryItemResponseDto> UpdateAsync(int supplierId, int id, UpdateInventoryItemDto dto)
    {
        var item = await Load(supplierId, id);
        var name = dto.Name.Trim();

        if (await _db.InventoryItems.AnyAsync(i => i.SupplierId == supplierId && i.Name == name && i.Id != id))
            throw new ConflictException($"You already have an inventory item named '{name}'.");

        item.Name = name;
        item.Category = dto.Category.Trim();
        item.Unit = dto.Unit.Trim();
        item.UnitPrice = dto.UnitPrice;
        item.ReorderLevel = dto.ReorderLevel;
        item.IsActive = dto.IsActive;
        item.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return item.ToDto();
    }

    public async Task<InventoryItemResponseDto> AdjustStockAsync(int supplierId, int id, StockAdjustmentDto dto)
    {
        var item = await Load(supplierId, id);
        var change = dto.QuantityChange ?? 0;
        if (change == 0)
            throw new BadRequestException("Quantity change cannot be zero.");

        var type = change > 0 ? StockMovementType.Restock : StockMovementType.Adjustment;
        StockHelper.Apply(_db, item, change, type, dto.Reason);
        await _db.SaveChangesAsync();
        return item.ToDto();
    }

    public async Task<IReadOnlyList<StockMovementResponseDto>> MovementsAsync(int supplierId, int id)
    {
        await Load(supplierId, id);
        var moves = await _db.StockMovements.AsNoTracking()
            .Where(m => m.InventoryItemId == id)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .ToListAsync();
        return moves.Select(m => m.ToDto()).ToList();
    }

    private async Task<InventoryItem> Load(int supplierId, int id) =>
        await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == id && i.SupplierId == supplierId)
        ?? throw new KeyNotFoundException($"Inventory item {id} was not found.");
}
