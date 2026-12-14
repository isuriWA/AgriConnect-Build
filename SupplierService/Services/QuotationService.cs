using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Services;

public class QuotationService : IQuotationService
{
    private readonly SupplierDbContext _db;
    private readonly IOfficerCallbackClient _officer;

    public QuotationService(SupplierDbContext db, IOfficerCallbackClient officer)
    {
        _db = db;
        _officer = officer;
    }

    public async Task<IReadOnlyList<QuotationResponseDto>> ListAsync(int supplierId, QuotationStatus? status)
    {
        var query = _db.Quotations.AsNoTracking().Include(q => q.SupplyRequest).Where(q => q.SupplierId == supplierId);
        if (status.HasValue) query = query.Where(q => q.Status == status);

        var list = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();
        return list.Select(q => q.ToDto()).ToList();
    }

    public async Task<QuotationResponseDto> GetAsync(int supplierId, int id) => (await Load(supplierId, id)).ToDto();

    public async Task<QuotationResponseDto> CreateAsync(int supplierId, CreateQuotationDto dto)
    {
        var supplier = await _db.Suppliers.Include(s => s.Regions).FirstOrDefaultAsync(s => s.Id == supplierId)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} was not found.");

        var request = await _db.SupplyRequests.FirstOrDefaultAsync(r => r.Id == dto.SupplyRequestId)
            ?? throw new KeyNotFoundException($"Supply request {dto.SupplyRequestId} was not found.");

        if (supplier.Regions.All(r => r.District != request.Region))
            throw new ForbiddenException("This request is outside the districts you serve.");

        if (request.Status != SupplyRequestStatus.Open)
            throw new ConflictException("This supply request is no longer open for quotations.");

        if (await _db.Quotations.AnyAsync(q => q.SupplyRequestId == request.Id && q.SupplierId == supplierId
                && q.Status != QuotationStatus.Withdrawn && q.Status != QuotationStatus.Cancelled))
            throw new ConflictException("You have already quoted for this request.");

        var deliveryDate = dto.EstimatedDeliveryDate!.Value;
        if (deliveryDate.Date < DateTime.UtcNow.Date)
            throw new BadRequestException("Estimated delivery date cannot be in the past.");

        if (dto.InventoryItemId.HasValue)
        {
            var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == dto.InventoryItemId && i.SupplierId == supplierId)
                ?? throw new KeyNotFoundException($"Inventory item {dto.InventoryItemId} was not found.");
            if (!item.IsActive)
                throw new BadRequestException("That inventory item is inactive.");
            if (item.QuantityInStock < dto.QuantityOffered)
                throw new ConflictException($"Insufficient stock. Available: {item.QuantityInStock} {item.Unit}.");
        }

        var quotation = new Quotation
        {
            SupplyRequestId = request.Id,
            SupplierId = supplierId,
            InventoryItemId = dto.InventoryItemId,
            UnitPrice = dto.UnitPrice,
            QuantityOffered = dto.QuantityOffered,
            EstimatedDeliveryDate = deliveryDate,
            Notes = dto.Notes?.Trim()
        };
        _db.Quotations.Add(quotation);
        await _db.SaveChangesAsync();

        quotation.SupplyRequest = request;
        await PushAsync(quotation, supplier);
        return quotation.ToDto();
    }

    public async Task<QuotationResponseDto> WithdrawAsync(int supplierId, int id)
    {
        var quotation = await Load(supplierId, id);
        if (quotation.Status != QuotationStatus.Submitted)
            throw new ConflictException($"A {quotation.Status} quotation cannot be withdrawn.");
        if (quotation.OfficerSyncStatus == CallbackStatus.Sent)
            throw new ConflictException("This quotation has already been forwarded to the officer and can no longer be withdrawn.");

        quotation.Status = QuotationStatus.Withdrawn;
        await _db.SaveChangesAsync();
        return quotation.ToDto();
    }

    public async Task<QuotationResponseDto> ResendAsync(int supplierId, int id)
    {
        var quotation = await Load(supplierId, id);
        if (quotation.Status != QuotationStatus.Submitted)
            throw new ConflictException($"A {quotation.Status} quotation cannot be resent.");
        if (quotation.OfficerSyncStatus == CallbackStatus.Sent)
            throw new ConflictException("This quotation has already been forwarded to the officer.");

        var supplier = await _db.Suppliers.FindAsync(supplierId)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} was not found.");
        await PushAsync(quotation, supplier);
        return quotation.ToDto();
    }

    private async Task PushAsync(Quotation q, Supplier supplier)
    {
        var payload = new OfficerQuotationPayload(
            q.Id, supplier.Id, supplier.CompanyName, q.UnitPrice, q.QuantityOffered, q.EstimatedDeliveryDate, q.Notes);

        var result = await _officer.SendQuotationAsync(q.SupplyRequest!.SourceRequestId, payload);

        q.OfficerSyncAttempts++;
        q.LastSyncAt = DateTime.UtcNow;
        q.OfficerSyncStatus = result.Success ? CallbackStatus.Sent : CallbackStatus.Failed;
        q.LastSyncError = result.Success ? null : result.Error;
        await _db.SaveChangesAsync();
    }

    private async Task<Quotation> Load(int supplierId, int id) =>
        await _db.Quotations.Include(q => q.SupplyRequest)
            .FirstOrDefaultAsync(q => q.Id == id && q.SupplierId == supplierId)
        ?? throw new KeyNotFoundException($"Quotation {id} was not found.");
}
