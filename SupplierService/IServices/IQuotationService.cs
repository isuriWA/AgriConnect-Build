using SupplierService.DTOs;
using SupplierService.Entities;

namespace SupplierService.IServices;

public interface IQuotationService
{
    Task<IReadOnlyList<QuotationResponseDto>> ListAsync(int supplierId, QuotationStatus? status);
    Task<QuotationResponseDto> GetAsync(int supplierId, int id);
    Task<QuotationResponseDto> CreateAsync(int supplierId, CreateQuotationDto dto);
    Task<QuotationResponseDto> WithdrawAsync(int supplierId, int id);
    Task<QuotationResponseDto> ResendAsync(int supplierId, int id);
}
