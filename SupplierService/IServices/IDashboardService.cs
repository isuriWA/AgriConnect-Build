using SupplierService.DTOs;

namespace SupplierService.IServices;

public interface IDashboardService
{
    Task<SupplierDashboardDto> GetAsync(int supplierId);
}
