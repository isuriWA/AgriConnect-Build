using AdminService.DTOs;

namespace AdminService.IServices;

public interface IAdminAccountService
{
    Task<AdminResponseDto> GetAsync(int adminId);
    Task<IReadOnlyList<AdminResponseDto>> ListAsync();
    Task<AdminResponseDto> CreateAsync(int actingAdminId, string actingAdminName, CreateAdminDto dto);
    Task<AdminResponseDto> SetStatusAsync(int actingAdminId, string actingAdminName, int targetId, bool isActive);
}
