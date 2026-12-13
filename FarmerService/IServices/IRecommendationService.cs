using FarmerService.DTOs;

namespace FarmerService.IServices;

/// <summary>Officers' advice for a farmer. The recommendations live in the Officer service; this reads them.</summary>
public interface IRecommendationService
{
    Task<IEnumerable<OfficerRecommendationDto>> GetForFarmerAsync(int farmerId);
}