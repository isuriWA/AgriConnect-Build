using AdminService.Entities;

namespace AdminService.DTOs;

public record ServiceSummaryDto(
    PlatformService Service, bool Reachable, long ResponseMs, string? Error,
    IReadOnlyDictionary<string, decimal> Metrics, DateTime CheckedAt);

public record TransactionListResponseDto(
    IReadOnlyList<PlatformTransactionDto> Transactions, int Total, IReadOnlyList<ServiceFetchStatusDto> Services);
