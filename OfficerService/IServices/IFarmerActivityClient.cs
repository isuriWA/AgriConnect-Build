using OfficerService.DTOs;

namespace OfficerService.IServices;

public interface IFarmerActivityClient
{
    Task<IReadOnlyList<FarmerActivityDto>> GetRecentAsync(int limit, CancellationToken ct = default);
}
