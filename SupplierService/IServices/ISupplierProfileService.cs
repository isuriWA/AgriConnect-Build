using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface ISupplierProfileService
{
    Task<SupplierResponseDto> GetAsync(int supplierId);
    Task<SupplierResponseDto> UpdateAsync(int supplierId, UpdateSupplierDto dto);
    Task<SupplierResponseDto> UpdateDistrictsAsync(int supplierId, UpdateDistrictsDto dto);
}
