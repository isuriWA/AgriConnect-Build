using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Validation;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

/// <summary>
/// Life of a supply request:
/// Submitted -> (sent to the Officer service, suppliers told) -> UnderVerification
/// -> (officer's decision arrives) -> Approved / Rejected -> (farmer confirms an order) -> OrderConfirmed.
/// A failed call to another service never loses the request: it stays Submitted and can be resent.
/// </summary>
public class SupplyRequestService : ISupplyRequestService
{
    private readonly FarmerDbContext _db;
    private readonly IOfficerServiceClient _officer;
    private readonly ISupplierServiceClient _supplier;

    public SupplyRequestService(FarmerDbContext db, IOfficerServiceClient officer, ISupplierServiceClient supplier)
    {
        _db = db;
        _officer = officer;
        _supplier = supplier;
    }

    // ---------- Farmer: create, edit, cancel, resend ----------

    public async Task<SupplyRequestResponseDto> CreateAsync(int farmerId, CreateSupplyRequestDto dto)
    {
        var farmer = await _db.Farmers.FindAsync(farmerId)
            ?? throw new KeyNotFoundException($"Farmer {farmerId} was not found.");

        if (!farmer.IsActive)
            throw new ForbiddenException("This account has been deactivated. Contact the administrator.");

        EnsureNotInThePast(dto.PreferredDate);

        var request = new SupplyRequest
        {
            // Temporary unique value; replaced with SR-yyyy-nnnnn once the Id is known.
            ReferenceNumber = Guid.NewGuid().ToString("N")[..24],
            FarmerId = farmer.Id,
            Farmer = farmer,
            ItemName = dto.ItemName.Trim(),
            Quantity = dto.Quantity,
            DeliveryLocation = dto.DeliveryLocation.Trim(),
            Region = SriLankaDistricts.Normalize(dto.Region) ?? farmer.Region,
            PreferredDate = dto.PreferredDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _db.SupplyRequests.Add(request);
        await _db.SaveChangesAsync();

        request.ReferenceNumber = $"SR-{request.CreatedAt:yyyy}-{request.Id:D5}";
        await _db.SaveChangesAsync();

        await DispatchAsync(request, farmer);

        return ToDto(request);
    }

    public async Task<SupplyRequestResponseDto> UpdateAsync(int id, int farmerId, UpdateSupplyRequestDto dto)
    {
        var request = await LoadOwnedAsync(id, farmerId);

        if (request.Status != SupplyRequestStatus.Submitted || request.OfficerSyncStatus == SyncStatus.Sent)
            throw new InvalidOperationException(
                "This request has already been sent for verification and can no longer be edited. " +
                "Cancel it and submit a new one instead.");

        EnsureNotInThePast(dto.PreferredDate);

        request.ItemName = dto.ItemName.Trim();
        request.Quantity = dto.Quantity;
        request.DeliveryLocation = dto.DeliveryLocation.Trim();
        request.Region = SriLankaDistricts.Normalize(dto.Region) ?? request.Farmer!.Region;
        request.PreferredDate = dto.PreferredDate;
        request.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        request.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDto(request);
    }

    public async Task<SupplyRequestResponseDto> CancelAsync(int id, int farmerId)
    {
        var request = await LoadOwnedAsync(id, farmerId);

        if (request.Status is not (SupplyRequestStatus.Submitted
            or SupplyRequestStatus.UnderVerification
            or SupplyRequestStatus.Approved))
        {
            throw new InvalidOperationException($"A request that is {request.Status} cannot be cancelled.");
        }

        request.Status = SupplyRequestStatus.Cancelled;
        request.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ToDto(request);
    }

    public async Task<SupplyRequestResponseDto> ResendAsync(int id, int farmerId)
    {
        var request = await LoadOwnedAsync(id, farmerId);

        if (request.Status is not (SupplyRequestStatus.Submitted or SupplyRequestStatus.UnderVerification))
            throw new InvalidOperationException($"A request that is {request.Status} cannot be resent.");

        if (request.OfficerSyncStatus == SyncStatus.Sent && request.SupplierNotifyStatus == SyncStatus.Sent)
            throw new InvalidOperationException("Nothing to resend: the officer and the suppliers already have this request.");

        await DispatchAsync(request, request.Farmer!);
        return ToDto(request);
    }

    // ---------- Farmer: read ----------

    public async Task<IEnumerable<SupplyRequestResponseDto>> GetAllAsync(int farmerId, SupplyRequestStatus? status)
    {
        var query = BaseQuery().AsNoTracking().Where(r => r.FarmerId == farmerId);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var items = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return items.Select(ToDto);
    }

    public async Task<SupplyRequestResponseDto> GetByIdAsync(int id, int farmerId) =>
        ToDto(await LoadOwnedAsync(id, farmerId));

    public async Task<IEnumerable<ApprovedQuotationDto>> GetQuotationsAsync(int id, int farmerId)
    {
        var request = await LoadOwnedAsync(id, farmerId);
        return ToQuotationDtos(request);
    }

    public async Task<OfficerVerificationStatusDto> GetVerificationStatusAsync(int id, int farmerId)
    {
        var request = await LoadOwnedAsync(id, farmerId);

        if (request.OfficerSyncStatus != SyncStatus.Sent)
            throw new InvalidOperationException(
                "This request has not reached the Officer service yet. Use the resend action first.");

        var result = await _officer.GetVerificationStatusAsync(request.Id);
        if (!result.Success || result.Data is null)
            throw new ExternalServiceException(result.Error ?? "The Officer service did not return a status.");

        return result.Data;
    }

    // ---------- Called by the Officer service ----------

    public async Task<SupplyRequestResponseDto> ReceiveVerificationResultAsync(int sourceRequestId, VerificationResultDto dto)
    {
        if (dto.SourceRequestId != sourceRequestId)
            throw new InvalidOperationException("The sourceRequestId in the body does not match the one in the URL.");

        var approved = dto.Decision.Equals("Approved", StringComparison.OrdinalIgnoreCase);
        var rejected = dto.Decision.Equals("Rejected", StringComparison.OrdinalIgnoreCase);
        if (!approved && !rejected)
            throw new InvalidOperationException("Decision must be \"Approved\" or \"Rejected\".");

        var request = await BaseQuery().FirstOrDefaultAsync(r => r.Id == sourceRequestId)
            ?? throw new KeyNotFoundException($"Supply request {sourceRequestId} was not found.");

        // A late decision for a request the farmer already cancelled or ordered against is acknowledged
        // but changes nothing. Returning success stops the Officer service from retrying forever.
        if (request.Status is SupplyRequestStatus.OrderConfirmed or SupplyRequestStatus.Cancelled)
            return ToDto(request);

        request.VerificationReference = dto.ReferenceNumber.Trim();
        request.VerificationRemarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim();
        request.VerificationDecidedAt = dto.DecidedAt == default ? DateTime.UtcNow : dto.DecidedAt;
        request.VerifiedByOfficerId = dto.OfficerId;
        request.VerifiedByOfficerName = string.IsNullOrWhiteSpace(dto.OfficerName) ? null : dto.OfficerName.Trim();
        request.Status = approved ? SupplyRequestStatus.Approved : SupplyRequestStatus.Rejected;
        request.UpdatedAt = DateTime.UtcNow;

        // Update in place (rather than delete and re-insert) so receiving the same decision twice is harmless.
        var incoming = approved
            ? dto.ApprovedQuotations.DistinctBy(q => q.SourceQuotationId).ToList()
            : new List<ApprovedQuotationInputDto>();

        var incomingIds = incoming.Select(q => q.SourceQuotationId).ToHashSet();
        foreach (var gone in request.Quotations.Where(q => !incomingIds.Contains(q.SourceQuotationId)).ToList())
            _db.ApprovedQuotations.Remove(gone);

        foreach (var q in incoming)
        {
            var totalPrice = q.TotalPrice > 0 ? q.TotalPrice : q.UnitPrice * request.Quantity;
            var existing = request.Quotations.FirstOrDefault(x => x.SourceQuotationId == q.SourceQuotationId);

            if (existing is null)
            {
                request.Quotations.Add(new ApprovedQuotation
                {
                    SourceQuotationId = q.SourceQuotationId,
                    SupplierId = q.SupplierId,
                    SupplierName = q.SupplierName.Trim(),
                    UnitPrice = q.UnitPrice,
                    TotalPrice = totalPrice,
                    StockQuantity = q.StockQuantity,
                    EstimatedDeliveryDate = q.EstimatedDeliveryDate,
                    Suitability = q.Suitability.Trim(),
                    SuitabilityNotes = string.IsNullOrWhiteSpace(q.SuitabilityNotes) ? null : q.SuitabilityNotes.Trim()
                });
            }
            else
            {
                existing.SupplierName = q.SupplierName.Trim();
                existing.UnitPrice = q.UnitPrice;
                existing.TotalPrice = totalPrice;
                existing.StockQuantity = q.StockQuantity;
                existing.EstimatedDeliveryDate = q.EstimatedDeliveryDate;
                existing.Suitability = q.Suitability.Trim();
                existing.SuitabilityNotes = string.IsNullOrWhiteSpace(q.SuitabilityNotes) ? null : q.SuitabilityNotes.Trim();
            }
        }

        await _db.SaveChangesAsync();
        return ToDto(request);
    }

    // ---------- Called by the Supplier service ----------

    public async Task<IEnumerable<OpenSupplyRequestDto>> GetOpenForSuppliersAsync(string? region, string? itemName)
    {
        var query = _db.SupplyRequests.AsNoTracking().Include(r => r.Farmer)
            .Where(r => r.Status == SupplyRequestStatus.UnderVerification
                        && r.OfficerSyncStatus == SyncStatus.Sent);

        if (!string.IsNullOrWhiteSpace(region))
        {
            var normalized = SriLankaDistricts.Normalize(region) ?? region.Trim();
            query = query.Where(r => r.Region == normalized);
        }

        if (!string.IsNullOrWhiteSpace(itemName))
        {
            var term = itemName.Trim();
            query = query.Where(r => r.ItemName.Contains(term));
        }

        var items = await query.OrderBy(r => r.PreferredDate).ToListAsync();

        return items.Select(r => new OpenSupplyRequestDto(
            r.Id, r.ReferenceNumber, r.FarmerId, r.Farmer?.FullName ?? string.Empty,
            r.ItemName, r.Quantity, r.DeliveryLocation, r.Region, r.PreferredDate, r.Notes, r.CreatedAt));
    }

    // ---------- Helpers ----------

    /// <summary>Send the request to the Officer service, then announce it to suppliers. Each step is retried only if it has not succeeded yet.</summary>
    private async Task DispatchAsync(SupplyRequest request, Farmer farmer)
    {
        if (request.OfficerSyncStatus != SyncStatus.Sent)
        {
            request.OfficerSyncAttempts++;
            request.LastOfficerSyncAt = DateTime.UtcNow;

            var result = await _officer.ForwardRequestAsync(new ForwardRequestPayload(
                request.Id, farmer.Id, farmer.FullName, request.Region, request.ItemName,
                request.Quantity, request.DeliveryLocation, request.PreferredDate));

            if (result.Success)
            {
                request.OfficerSyncStatus = SyncStatus.Sent;
                request.LastOfficerSyncError = null;
                if (request.Status == SupplyRequestStatus.Submitted)
                    request.Status = SupplyRequestStatus.UnderVerification;
            }
            else
            {
                request.OfficerSyncStatus = SyncStatus.Failed;
                request.LastOfficerSyncError = result.Error.Shorten();
            }

            await _db.SaveChangesAsync();
        }

        // Suppliers can only quote once the Officer service knows the request, so wait for that first.
        if (request.OfficerSyncStatus == SyncStatus.Sent && request.SupplierNotifyStatus != SyncStatus.Sent)
        {
            var result = await _supplier.NotifyNewRequestAsync(new SupplierNewRequestPayload(
                request.Id, request.ReferenceNumber, farmer.Id, farmer.FullName, request.Region,
                request.ItemName, request.Quantity, request.DeliveryLocation, request.PreferredDate, request.Notes));

            request.SupplierNotifyStatus = result.Success ? SyncStatus.Sent : SyncStatus.Failed;
            request.LastSupplierNotifyError = result.Success ? null : result.Error.Shorten();

            await _db.SaveChangesAsync();
        }
    }

    private IQueryable<SupplyRequest> BaseQuery() =>
        _db.SupplyRequests
            .Include(r => r.Farmer)
            .Include(r => r.Quotations)
            .Include(r => r.Order);

    private async Task<SupplyRequest> LoadOwnedAsync(int id, int farmerId)
    {
        var request = await BaseQuery().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new KeyNotFoundException($"Supply request {id} was not found.");

        if (request.FarmerId != farmerId)
            throw new ForbiddenException("This supply request belongs to another farmer.");

        return request;
    }

    private static void EnsureNotInThePast(DateTime preferredDate)
    {
        if (preferredDate.Date < DateTime.UtcNow.Date)
            throw new InvalidOperationException("The preferred date cannot be in the past.");
    }

    private static IReadOnlyList<ApprovedQuotationDto> ToQuotationDtos(SupplyRequest r) =>
        r.Quotations
            .OrderBy(q => q.TotalPrice)
            .ThenBy(q => q.EstimatedDeliveryDate)
            .Select(q => new ApprovedQuotationDto(
                q.Id, q.SourceQuotationId, q.SupplierId, q.SupplierName, q.UnitPrice, q.TotalPrice,
                q.StockQuantity, q.EstimatedDeliveryDate,
                q.EstimatedDeliveryDate.Date <= r.PreferredDate.Date,
                q.Suitability, q.SuitabilityNotes, q.IsSelected))
            .ToList();

    private static SupplyRequestResponseDto ToDto(SupplyRequest r) =>
        new(r.Id, r.ReferenceNumber, r.FarmerId, r.Farmer?.FullName ?? string.Empty,
            r.ItemName, r.Quantity, r.DeliveryLocation, r.Region, r.PreferredDate, r.Notes,
            r.Status, r.CreatedAt,
            r.OfficerSyncStatus, r.OfficerSyncAttempts, r.LastOfficerSyncError,
            r.SupplierNotifyStatus,
            r.VerificationReference, r.VerificationRemarks, r.VerificationDecidedAt, r.VerifiedByOfficerName,
            r.Order?.Id,
            ToQuotationDtos(r));
}
