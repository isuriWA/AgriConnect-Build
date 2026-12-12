using AdminService.DTOs;
using AdminService.Entities;

namespace AdminService.IServices;

public interface IUserManagementService
{
    Task<UserListResponseDto> ListAsync(PlatformService? service, bool? isActive, string? search);
    Task<UserStatusResultDto> SetStatusAsync(int adminId, string adminName, PlatformService service, int userId, SetStatusDto dto);
    Task<IReadOnlyList<ServiceUserCountDto>> CountsAsync();
}
