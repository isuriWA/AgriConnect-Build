using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

/// <summary>
/// Order confirmation: after the officer approves a request, the farmer picks one approved quotation.
/// The order is stored here and the Supplier service is told. The supplier then reports delivery progress.
/// </summary>
public class OrderService : IOrderService
{
    private readonly FarmerDbContext _db;
    private readonly ISupplierServiceClient _supplier;

    public OrderService(FarmerDbContext db, ISupplierServiceClient supplier)
    {
        _db = db;
        _supplier = supplier;
    }

    public async Task<OrderResponseDto> ConfirmAsync(int farmerId, int supplyRequestId, ConfirmOrderDto dto)
    {
        var request = await _db.SupplyRequests
                .Include(r => r.Farmer)
                .Include(r => r.Quotations)
                .Include(r => r.Order)
                .FirstOrDefaultAsync(r => r.Id == supplyRequestId)
            ?? throw new KeyNotFoundException($"Supply request {supplyRequestId} was not found.");

        if (request.FarmerId != farmerId)
            throw new ForbiddenException("This supply request belongs to another farmer.");

        if (!request.Farmer!.IsActive)
            throw new ForbiddenException("This account has been deactivated. Contact the administrator.");

        if (request.Order is not null)
            throw new ConflictException("An order has already been confirmed for this supply request.");

        if (request.Status != SupplyRequestStatus.Approved)
            throw new InvalidOperationException(
                $"Only approved supply requests can be confirmed. This one is {request.Status}.");

        var quotation = request.Quotations.FirstOrDefault(q => q.Id == dto.ApprovedQuotationId)
            ?? throw new KeyNotFoundException(
                $"Quotation {dto.ApprovedQuotationId} is not one of the approved quotations for this request.");

        if (quotation.StockQuantity < request.Quantity)
            throw new InvalidOperationException(
                $"{quotation.SupplierName} only has {quotation.StockQuantity} in stock, but {request.Quantity} is needed.");

        var order = new Order
        {
            // Temporary unique value; replaced with ORD-yyyy-nnnnn once the Id is known.
            OrderNumber = Guid.NewGuid().ToString("N")[..24],
            SupplyRequestId = request.Id,
            SupplyRequest = request,
            FarmerId = farmerId,
            Farmer = request.Farmer,
            ApprovedQuotationId = quotation.Id,
            SourceQuotationId = quotation.SourceQuotationId,
            SupplierId = quotation.SupplierId,
            SupplierName = quotation.SupplierName,
            ItemName = request.ItemName,
            Quantity = request.Quantity,
            UnitPrice = quotation.UnitPrice,
            TotalPrice = quotation.TotalPrice,
            DeliveryLocation = request.DeliveryLocation,
            ExpectedDeliveryDate = quotation.EstimatedDeliveryDate,
            DeliveryInstructions = string.IsNullOrWhiteSpace(dto.DeliveryInstructions) ? null : dto.DeliveryInstructions.Trim()
        };

        quotation.IsSelected = true;
        request.Status = SupplyRequestStatus.OrderConfirmed;
        request.UpdatedAt = DateTime.UtcNow;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        order.OrderNumber = $"ORD-{order.ConfirmedAt:yyyy}-{order.Id:D5}";
        await _db.SaveChangesAsync();

        await NotifySupplierAsync(order);

        return ToDto(order);
    }

    public async Task<IEnumerable<OrderResponseDto>> GetAllAsync(int farmerId, OrderStatus? status)
    {
        var query = OrderQuery().AsNoTracking().Where(o => o.FarmerId == farmerId);

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var orders = await query.OrderByDescending(o => o.ConfirmedAt).ToListAsync();
        return orders.Select(ToDto);
    }

    public async Task<OrderResponseDto> GetByIdAsync(int id, int farmerId) =>
        ToDto(await LoadOwnedAsync(id, farmerId));

    public async Task<OrderResponseDto> CancelAsync(int id, int farmerId)
    {
        var order = await LoadOwnedAsync(id, farmerId);

        if (order.Status != OrderStatus.Confirmed)
            throw new InvalidOperationException(
                $"Only an order that has not started delivery can be cancelled. This one is {order.Status}.");

        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = DateTime.UtcNow;
        order.SupplyRequest!.Status = SupplyRequestStatus.Cancelled;
        order.SupplyRequest.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Tell the supplier only if it ever heard about the order. A failure is recorded, not thrown.
        if (order.SupplierSyncStatus == SyncStatus.Sent)
        {
            var result = await _supplier.NotifyOrderCancelledAsync(new SupplierOrderCancelledPayload(
                order.Id, order.OrderNumber, order.SupplyRequestId, order.SupplierId, order.CancelledAt.Value));

            if (!result.Success)
            {
                order.LastSupplierSyncError = $"Cancellation not delivered: {result.Error}".Shorten();
                await _db.SaveChangesAsync();
            }
        }

        return ToDto(order);
    }

    public async Task<OrderResponseDto> ResendToSupplierAsync(int id, int farmerId)
    {
        var order = await LoadOwnedAsync(id, farmerId);

        if (order.Status != OrderStatus.Confirmed)
            throw new InvalidOperationException($"An order that is {order.Status} cannot be resent.");

        if (order.SupplierSyncStatus == SyncStatus.Sent)
            throw new InvalidOperationException("The supplier already has this order.");

        await NotifySupplierAsync(order);
        return ToDto(order);
    }

    public async Task<OrderResponseDto> UpdateDeliveryStatusAsync(int id, UpdateDeliveryStatusDto dto)
    {
        if (dto.Status is not (OrderStatus.InTransit or OrderStatus.Delivered))
            throw new InvalidOperationException("Status must be InTransit or Delivered.");

        var order = await OrderQuery().FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new KeyNotFoundException($"Order {id} was not found.");

        // Same status again (the supplier retried): acknowledge without changing anything.
        if (order.Status == dto.Status)
            return ToDto(order);

        if (order.Status is OrderStatus.Cancelled or OrderStatus.Delivered)
            throw new ConflictException($"This order is already {order.Status} and can no longer change.");

        order.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.Notes))
            order.DeliveryNotes = dto.Notes.Trim();

        if (dto.Status == OrderStatus.Delivered)
            order.DeliveredAt = dto.DeliveredAt ?? DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDto(order);
    }

    // ---------- Helpers ----------

    private async Task NotifySupplierAsync(Order order)
    {
        order.SupplierSyncAttempts++;
        order.LastSupplierSyncAt = DateTime.UtcNow;

        var farmer = order.Farmer!;
        var result = await _supplier.NotifyOrderConfirmedAsync(new SupplierOrderPayload(
            order.Id, order.OrderNumber, order.SupplyRequestId, order.SourceQuotationId, order.SupplierId,
            farmer.Id, farmer.FullName, farmer.Phone,
            order.ItemName, order.Quantity, order.UnitPrice, order.TotalPrice,
            order.DeliveryLocation, order.ExpectedDeliveryDate, order.DeliveryInstructions, order.ConfirmedAt));

        order.SupplierSyncStatus = result.Success ? SyncStatus.Sent : SyncStatus.Failed;
        order.LastSupplierSyncError = result.Success ? null : result.Error.Shorten();

        await _db.SaveChangesAsync();
    }

    private IQueryable<Order> OrderQuery() =>
        _db.Orders
            .Include(o => o.Farmer)
            .Include(o => o.SupplyRequest);

    private async Task<Order> LoadOwnedAsync(int id, int farmerId)
    {
        var order = await OrderQuery().FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new KeyNotFoundException($"Order {id} was not found.");

        if (order.FarmerId != farmerId)
            throw new ForbiddenException("This order belongs to another farmer.");

        return order;
    }

    private static OrderResponseDto ToDto(Order o) =>
        new(o.Id, o.OrderNumber, o.SupplyRequestId, o.SupplyRequest?.ReferenceNumber ?? string.Empty,
            o.FarmerId, o.Farmer?.FullName ?? string.Empty,
            o.SupplierId, o.SupplierName, o.ItemName, o.Quantity, o.UnitPrice, o.TotalPrice,
            o.DeliveryLocation, o.ExpectedDeliveryDate, o.DeliveryInstructions,
            o.Status, o.ConfirmedAt, o.DeliveredAt, o.CancelledAt, o.DeliveryNotes,
            o.SupplierSyncStatus, o.SupplierSyncAttempts, o.LastSupplierSyncError);
}
