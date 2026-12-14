using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class OrderService : IOrderService
{
    private readonly SupplierDbContext _db;
    private readonly IFarmerCallbackClient _farmer;

    public OrderService(SupplierDbContext db, IFarmerCallbackClient farmer)
    {
        _db = db;
        _farmer = farmer;
    }

    public async Task<IReadOnlyList<OrderResponseDto>> ListAsync(int supplierId, DeliveryStatus? status)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.SupplierId == supplierId);
        if (status.HasValue) query = query.Where(o => o.Status == status);

        var list = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return list.Select(o => o.ToDto()).ToList();
    }

    public async Task<OrderResponseDto> GetAsync(int supplierId, int id) => (await Load(supplierId, id)).ToDto();

    public async Task<OrderResponseDto> UpdateStatusAsync(int supplierId, int id, UpdateDeliveryStatusDto dto)
    {
        var order = await Load(supplierId, id);
        var next = dto.Status!.Value;

        if (next == DeliveryStatus.Cancelled)
            return await CancelAsync(supplierId, id, new CancelOrderDto { Reason = dto.Note });

        var allowed = order.Status switch
        {
            DeliveryStatus.Confirmed => DeliveryStatus.Processing,
            DeliveryStatus.Processing => DeliveryStatus.Dispatched,
            DeliveryStatus.Dispatched => DeliveryStatus.Delivered,
            _ => (DeliveryStatus?)null
        };

        if (allowed is null)
            throw new ConflictException($"A {order.Status} order cannot be updated.");
        if (next != allowed)
            throw new ConflictException($"Order is {order.Status}. The next status must be {allowed}.");

        order.Status = next;
        order.StatusNote = dto.Note?.Trim();
        order.UpdatedAt = DateTime.UtcNow;
        if (next == DeliveryStatus.Delivered) order.DeliveredAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await PushAsync(order);
        return order.ToDto();
    }

    public async Task<OrderResponseDto> CancelAsync(int supplierId, int id, CancelOrderDto dto)
    {
        var order = await Load(supplierId, id);
        await CancelCoreAsync(order, dto.Reason);
        await PushAsync(order);
        return order.ToDto();
    }

    public async Task<OrderResponseDto> CancelFromFarmerAsync(int sourceOrderId, string? reason)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.SourceOrderId == sourceOrderId)
            ?? throw new KeyNotFoundException($"Order {sourceOrderId} was not found.");
        if (order.Status == DeliveryStatus.Cancelled) return order.ToDto();

        await CancelCoreAsync(order, reason ?? "Cancelled by farmer");
        return order.ToDto();
    }

    public async Task<OrderResponseDto> ResendAsync(int supplierId, int id)
    {
        var order = await Load(supplierId, id);
        if (order.FarmerSyncStatus == CallbackStatus.Sent)
            throw new ConflictException("The farmer has already been notified of the current status.");

        await PushAsync(order);
        return order.ToDto();
    }

    /// <summary>Marks the order cancelled and puts the reserved stock back.</summary>
    private async Task CancelCoreAsync(SupplierOrder order, string? reason)
    {
        if (order.Status == DeliveryStatus.Delivered)
            throw new ConflictException("A delivered order cannot be cancelled.");
        if (order.Status == DeliveryStatus.Cancelled)
            throw new ConflictException("This order is already cancelled.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        if (order.InventoryItemId.HasValue)
        {
            var item = await _db.InventoryItems.FindAsync(order.InventoryItemId.Value);
            if (item is not null)
                StockHelper.Apply(_db, item, order.Quantity, StockMovementType.OrderReturn,
                    $"Order #{order.Id} cancelled", order.Id);
        }

        order.Status = DeliveryStatus.Cancelled;
        order.StatusNote = reason?.Trim();
        order.UpdatedAt = DateTime.UtcNow;

        var quotation = await _db.Quotations.FindAsync(order.QuotationId);
        if (quotation is not null) quotation.Status = QuotationStatus.Cancelled;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private async Task PushAsync(SupplierOrder order)
    {
        var supplier = await _db.Suppliers.FindAsync(order.SupplierId);
        var payload = new FarmerDeliveryStatusPayload(
            order.SourceOrderId, order.SupplierId, supplier?.CompanyName ?? string.Empty,
            order.Status.ToString(), order.StatusNote, order.UpdatedAt);

        var result = await _farmer.SendDeliveryStatusAsync(order.SourceOrderId, payload);

        order.FarmerSyncAttempts++;
        order.LastSyncAt = DateTime.UtcNow;
        order.FarmerSyncStatus = result.Success ? CallbackStatus.Sent : CallbackStatus.Failed;
        order.LastSyncError = result.Success ? null : result.Error;
        await _db.SaveChangesAsync();
    }

    private async Task<SupplierOrder> Load(int supplierId, int id) =>
        await _db.Orders.FirstOrDefaultAsync(o => o.Id == id && o.SupplierId == supplierId)
        ?? throw new KeyNotFoundException($"Order {id} was not found.");
}
