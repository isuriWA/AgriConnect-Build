using AdminService.DTOs;

namespace AdminService.IServices;

public interface IAnalyticsService
{
    Task<AnalyticsOverviewDto> OverviewAsync(DateTime? from, DateTime? to);
}
