using FarmerService.DTOs;

namespace FarmerService.IServices;

public interface IFarmerProfileService
{
    Task<IEnumerable<FarmerResponseDto>> GetAllAsync(string? region, bool? isActive, string? search);
    Task<FarmerResponseDto> GetByIdAsync(int id);

    /// <summary>Farmers can only edit their own profile.</summary>
    Task<FarmerResponseDto> UpdateAsync(int id, int currentFarmerId, UpdateFarmerDto dto);

    /// <summary>Used by the Admin service to activate or deactivate an account.</summary>
    Task<FarmerResponseDto> SetActiveAsync(int id, bool isActive);
}
