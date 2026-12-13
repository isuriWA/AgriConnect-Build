using FarmerService.DTOs;
using FarmerService.Entities;

namespace FarmerService.IServices;

public interface ICropListingService
{
    // ----- Farmer screens -----
    Task<CropListingResponseDto> CreateAsync(int farmerId, CreateCropListingDto dto);
    Task<IEnumerable<CropListingResponseDto>> GetMineAsync(int farmerId, ListingStatus? status);
    Task<CropListingResponseDto> UpdateAsync(int id, int farmerId, UpdateCropListingDto dto);
    Task<CropListingResponseDto> SetStatusAsync(int id, int farmerId, ListingStatus status);
    Task DeleteAsync(int id, int farmerId);

    /// <summary>
    /// One listing. The inquiry counts are only filled in for the farmer who owns it
    /// (pass that farmer's id); everyone else sees zeros.
    /// </summary>
    Task<CropListingResponseDto> GetByIdAsync(int id, int? viewerFarmerId = null);

    // ----- Called by buyers' and suppliers' services (X-Api-Key) -----

    /// <summary>Active listings that are still on offer, newest first.</summary>
    Task<IEnumerable<CropListingResponseDto>> BrowseAsync(string? cropName, string? region, decimal? minPrice, decimal? maxPrice);
}
