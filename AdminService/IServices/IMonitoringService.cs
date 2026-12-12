using AdminService.DTOs;
using AdminService.Entities;

namespace AdminService.IServices;

public interface IMonitoringService
{
    Task<IReadOnlyList<ServiceSummaryDto>> HealthAsync();

    Task<TransactionListResponseDto> TransactionsAsync(
        PlatformService? service, string? type, string? status, string? region,
        DateTime? from, DateTime? to, string? search, int limit);

    Task<(IReadOnlyList<PlatformTransactionDto> Transactions,
        IReadOnlyList<ServiceFetchStatusDto> Statuses)> GetTransactionsAsync(
        PlatformService? service, DateTime? from, DateTime? to);
}
