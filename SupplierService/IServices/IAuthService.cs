using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterSupplierDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task ChangePasswordAsync(int supplierId, ChangePasswordDto dto);
}
