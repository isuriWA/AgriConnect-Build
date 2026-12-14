using SupplierService.DTOs;
using SupplierService.Entities;

namespace SupplierService.IServices;

public interface ISupplyRequestService
{
    Task<IReadOnlyList<SupplyRequestResponseDto>> ListAsync(int supplierId, SupplyRequestStatus? status, bool onlyUnquoted);
    Task<SupplyRequestResponseDto> GetAsync(int supplierId, int id);
}
