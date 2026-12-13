using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;

namespace AdminService.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IPlatformClient _client;
    private readonly IAuditService _audit;

    public UserManagementService(IPlatformClient client, IAuditService audit)
    {
        _client = client;
        _audit = audit;
    }

    public async Task<UserListResponseDto> ListAsync(PlatformService? service, bool? isActive, string? search)
    {
        var (users, statuses) = await FetchAllAsync(service);

        IEnumerable<PlatformUserDto> query = users;
        if (isActive.HasValue) query = query.Where(u => u.IsActive == isActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (u.Region?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var list = query.OrderBy(u => u.Service).ThenBy(u => u.Name).ToList();
        return new UserListResponseDto(list, list.Count, statuses);
    }

    public async Task<UserStatusResultDto> SetStatusAsync(
        int adminId, string adminName, PlatformService service, int userId, SetStatusDto dto)
    {
        var isActive = dto.IsActive!.Value;
        var result = await _client.SetUserStatusAsync(service, userId, isActive, dto.Reason);

        if (!result.Success)
        {
            if (result.StatusCode == 404)
                throw new KeyNotFoundException($"{service} user {userId} was not found.");
            if (result.StatusCode is null)
                throw new ServiceUnavailableException(result.Error ?? $"The {service} service is unavailable.");
            throw new BadRequestException(result.Error ?? "The service rejected the request.");
        }

        await _audit.LogAsync(adminId, adminName, isActive ? "ActivateUser" : "DeactivateUser",
            service.ToString(), "User", userId.ToString(), dto.Reason);

        return new UserStatusResultDto(service, userId, isActive);
    }

    public async Task<IReadOnlyList<ServiceUserCountDto>> CountsAsync()
    {
        var (users, statuses) = await FetchAllAsync(null);
        return statuses.Select(s =>
        {
            var mine = users.Where(u => u.Service == s.Service).ToList();
            var active = mine.Count(u => u.IsActive);
            return new ServiceUserCountDto(s.Service, s.Reachable, mine.Count, active, mine.Count - active);
        }).ToList();
    }

    private async Task<(List<PlatformUserDto> Users, List<ServiceFetchStatusDto> Statuses)> FetchAllAsync(PlatformService? service)
    {
        var targets = service.HasValue ? new[] { service.Value } : Enum.GetValues<PlatformService>();
        var results = await Task.WhenAll(targets.Select(async s => (Service: s, Result: await _client.GetUsersAsync(s))));

        var users = new List<PlatformUserDto>();
        var statuses = new List<ServiceFetchStatusDto>();

        foreach (var (s, r) in results)
        {
            statuses.Add(new ServiceFetchStatusDto(s, r.Success, r.Error));
            if (r.Success && r.Data is not null)
                users.AddRange(r.Data.Select(u => new PlatformUserDto(
                    s, u.Id, u.FullName, u.Email, u.Phone, u.Region, u.IsActive, u.CreatedAt, u.LastLoginAt)));
        }

        return (users, statuses);
    }
}
