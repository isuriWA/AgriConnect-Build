using System.Diagnostics;
using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;

namespace AdminService.Services;

public class MonitoringService : IMonitoringService
{
    private readonly IPlatformClient _client;

    public MonitoringService(IPlatformClient client) => _client = client;

    public async Task<IReadOnlyList<ServiceSummaryDto>> HealthAsync()
    {
        var results = new List<ServiceSummaryDto>();
        foreach (var service in Enum.GetValues<PlatformService>())
        {
            var watch = Stopwatch.StartNew();
            var result = await _client.GetSummaryAsync(service);
            watch.Stop();

            results.Add(new ServiceSummaryDto(
                service,
                result.Success,
                watch.ElapsedMilliseconds,
                result.Error,
                result.Data?.Metrics ?? new Dictionary<string, decimal>(),
                DateTime.UtcNow));
        }
        return results;
    }

    public async Task<TransactionListResponseDto> TransactionsAsync(
        PlatformService? service, string? type, string? status, string? region,
        DateTime? from, DateTime? to, string? search, int limit)
    {
        limit = Math.Clamp(limit, 1, 500);
        var (transactions, statuses) = await GetTransactionsAsync(service, from, to);

        IEnumerable<PlatformTransactionDto> query = transactions;
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(t => t.Type.Contains(type, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status.Contains(status, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(region))
            query = query.Where(t => t.Region?.Contains(region, StringComparison.OrdinalIgnoreCase) == true);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t =>
                t.Reference.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (t.Party?.Contains(search, StringComparison.OrdinalIgnoreCase) == true));

        var filtered = query.OrderByDescending(t => t.CreatedAt).ToList();
        return new TransactionListResponseDto(filtered.Take(limit).ToList(), filtered.Count, statuses);
    }

    public async Task<(IReadOnlyList<PlatformTransactionDto> Transactions,
        IReadOnlyList<ServiceFetchStatusDto> Statuses)> GetTransactionsAsync(
        PlatformService? service, DateTime? from, DateTime? to)
    {
        var targets = service.HasValue ? new[] { service.Value } : Enum.GetValues<PlatformService>();
        var results = await Task.WhenAll(targets.Select(async s =>
            (Service: s, Result: await _client.GetTransactionsAsync(s, from, to))));

        var transactions = new List<PlatformTransactionDto>();
        var statuses = new List<ServiceFetchStatusDto>();
        foreach (var (s, result) in results)
        {
            statuses.Add(new ServiceFetchStatusDto(s, result.Success, result.Error));
            if (result.Success && result.Data is not null)
            {
                transactions.AddRange(result.Data.Select(t => new PlatformTransactionDto(
                    s, t.Type, t.Id, t.Reference, t.Party, t.Region, t.Status, t.Amount, t.CreatedAt)));
            }
        }
        return (transactions, statuses);
    }
}
