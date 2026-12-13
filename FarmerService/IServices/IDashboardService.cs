using FarmerService.DTOs;

namespace FarmerService.IServices;

public interface IDashboardService
{
    Task<FarmerDashboardResponseDto> GetFarmerDashboardAsync(int farmerId);
    Task<PlatformSummaryDto> GetPlatformSummaryAsync();
}