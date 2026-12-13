using FarmerService.DTOs;
using FarmerService.IServices;

namespace FarmerService.Services;

/// <summary>Reads the officers' recommendations for a farmer from the Officer service.</summary>
public class RecommendationService : IRecommendationService
{
    private readonly IOfficerServiceClient _officer;

    public RecommendationService(IOfficerServiceClient officer)
    {
        _officer = officer;
    }

    public async Task<IEnumerable<OfficerRecommendationDto>> GetForFarmerAsync(int farmerId)
    {
        var result = await _officer.GetRecommendationsAsync(farmerId);

        if (!result.Success || result.Data is null)
            throw new ExternalServiceException(result.Error ?? "The Officer service did not return recommendations.");

        return result.Data.OrderByDescending(r => r.CreatedAt);
    }
}
