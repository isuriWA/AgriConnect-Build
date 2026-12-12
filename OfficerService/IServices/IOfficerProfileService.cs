using OfficerService.DTOs;

namespace OfficerService.IServices;

public interface IOfficerProfileService
{
    Task<IEnumerable<OfficerResponseDto>> GetAllAsync(string? region, bool? isActive);
    Task<OfficerResponseDto> GetByIdAsync(int id);

    Task<OfficerResponseDto> UpdateAsync(int id, int currentOfficerId, UpdateOfficerDto dto);

    Task<OfficerResponseDto> SetActiveAsync(int id, bool isActive);
}
