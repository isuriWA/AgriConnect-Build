using Microsoft.EntityFrameworkCore;
using SupplierService.Constants;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class IntegrationService : IIntegrationService
{
    private readonly SupplierDbContext _db;

    public IntegrationService(SupplierDbContext db) => _db = db;

    public async Task<(SupplyRequestResponseDto Request, bool Created)> ReceiveSupplyRequestAsync(ReceiveSupplyRequestDto dto)
    {
        var existing = await _db.SupplyRequests.AsNoTracking().FirstOrDefaultAsync(r => r.SourceRequestId == dto.SourceRequestId);
        if (existing is not null)
            return (existing.ToDto(null), false);

        var region = SriLankaDistricts.Normalize(new[] { dto.Region })[0];

        var request = new SupplyRequest
        {
            SourceRequestId = dto.SourceRequestId,
            ReferenceNumber = dto.ReferenceNumber.Trim(),
            FarmerName = dto.FarmerName.Trim(),
            Region = region,
            ItemName = dto.ItemName.Trim(),
            Quantity = dto.Quantity,
            Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "kg" : dto.Unit.Trim(),
            DeliveryLocation = dto.DeliveryLocation.Trim(),
            PreferredDeliveryDate = dto.PreferredDeliveryDate!.Value
        };

        _db.SupplyRequests.Add(request);
        await _db.SaveChangesAsync();
        return (request.ToDto(null), true);
    }

    public async Task<(OrderResponseDto Order, bool Created)> ReceiveOrderAsync(ReceiveOrderDto dto)
    {
        var existing = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.SourceOrderId == dto.SourceOrderId);
        if (existing is not null)
            return (existing.ToDto(), false);

        var quotation = await _db.Quotations.Include(q => q.SupplyRequest)
            .FirstOrDefaultAsync(q => q.Id == dto.SourceQuotationId)
            ?? throw new KeyNotFoundException($"Quotation {dto.SourceQuotationId} was not found.");

        if (quotation.Status != QuotationStatus.Submitted)
            throw new ConflictException($"Quotation {quotation.Id} is {quotation.Status} and cannot be ordered.");

        var request = quotation.SupplyRequest!;
        if (request.Status != SupplyRequestStatus.Open)
            throw new ConflictException("This supply request has already been closed.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        var order = new SupplierOrder
        {
            SourceOrderId = dto.SourceOrderId,
            SupplyRequestId = request.Id,
            QuotationId = quotation.Id,
            SupplierId = quotation.SupplierId,
            InventoryItemId = quotation.InventoryItemId,
            FarmerName = request.FarmerName,
            ItemName = request.ItemName,
            Quantity = quotation.QuantityOffered,
            UnitPrice = quotation.UnitPrice,
            TotalPrice = quotation.QuantityOffered * quotation.UnitPrice,
            DeliveryLocation = request.DeliveryLocation,
            ExpectedDeliveryDate = quotation.EstimatedDeliveryDate
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();   // gives the order an Id for the stock movement

        // Stock is deducted on order confirmation (returned if the order is cancelled).
        if (quotation.InventoryItemId.HasValue)
        {
            var item = await _db.InventoryItems.FindAsync(quotation.InventoryItemId.Value)
                ?? throw new KeyNotFoundException("The inventory item behind this quotation no longer exists.");
            StockHelper.Apply(_db, item, -order.Quantity, StockMovementType.OrderDeduction,
                $"Order #{order.Id}", order.Id);
        }

        quotation.Status = QuotationStatus.Ordered;
        request.Status = SupplyRequestStatus.Closed;

        // Other suppliers' quotes for this request lose out.
        var others = await _db.Quotations
            .Where(q => q.SupplyRequestId == request.Id && q.Id != quotation.Id && q.Status == QuotationStatus.Submitted)
            .ToListAsync();
        foreach (var o in others) o.Status = QuotationStatus.Cancelled;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return (order.ToDto(), true);
    }
}
