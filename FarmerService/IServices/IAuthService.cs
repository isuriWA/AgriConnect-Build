using FarmerService.DTOs;

namespace FarmerService.IServices;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterFarmerDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task ChangePasswordAsync(int farmerId, ChangePasswordDto dto);
}
