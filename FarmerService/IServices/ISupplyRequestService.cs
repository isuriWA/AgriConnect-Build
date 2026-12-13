using FarmerService.DTOs;
using FarmerService.Entities;

namespace FarmerService.IServices;

public interface ISupplyRequestService
{
    // ----- Farmer screens -----
    Task<SupplyRequestResponseDto> CreateAsync(int farmerId, CreateSupplyRequestDto dto);
    Task<IEnumerable<SupplyRequestResponseDto>> GetAllAsync(int farmerId, SupplyRequestStatus? status);
    Task<SupplyRequestResponseDto> GetByIdAsync(int id, int farmerId);

    /// <summary>Only while the request has not reached the Officer service.</summary>
    Task<SupplyRequestResponseDto> UpdateAsync(int id, int farmerId, UpdateSupplyRequestDto dto);

    Task<SupplyRequestResponseDto> CancelAsync(int id, int farmerId);

    /// <summary>Retry sending the request to the Officer service (and announcing it to suppliers) after a failure.</summary>
    Task<SupplyRequestResponseDto> ResendAsync(int id, int farmerId);

    /// <summary>The approved quotations, cheapest first, for the farmer to compare.</summary>
    Task<IEnumerable<ApprovedQuotationDto>> GetQuotationsAsync(int id, int farmerId);

    /// <summary>Asks the Officer service where the request stands right now.</summary>
    Task<OfficerVerificationStatusDto> GetVerificationStatusAsync(int id, int farmerId);

    // ----- Called by other services (X-Api-Key) -----

    /// <summary>Officer service: the officer's decision and the approved quotations. Safe to receive twice.</summary>
    Task<SupplyRequestResponseDto> ReceiveVerificationResultAsync(int sourceRequestId, VerificationResultDto dto);

    /// <summary>Supplier service: requests that are waiting for quotations.</summary>
    Task<IEnumerable<OpenSupplyRequestDto>> GetOpenForSuppliersAsync(string? region, string? itemName);
}
