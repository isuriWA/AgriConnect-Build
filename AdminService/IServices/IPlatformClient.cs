using AdminService.DTOs;
using AdminService.Entities;

namespace AdminService.IServices;
public interface IPlatformClient
{
    Task<RemoteResult<RemoteSummary>> GetSummaryAsync(PlatformService service, CancellationToken ct = default);
    Task<RemoteResult<List<RemoteUser>>> GetUsersAsync(PlatformService service, CancellationToken ct = default);
    Task<RemoteResult<List<RemoteTransaction>>> GetTransactionsAsync(PlatformService service, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<RemoteResult<List<RemoteFarmerActivity>>> GetFarmerActivitiesAsync(int limit, CancellationToken ct = default);
    Task<RemoteResult<bool>> SetUserStatusAsync(PlatformService service, int userId, bool isActive, string? reason, CancellationToken ct = default);
}
