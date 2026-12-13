using AdminService.DTOs;
using AdminService.IServices;

namespace AdminService.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IMonitoringService _monitoring;
    private readonly IUserManagementService _users;

    public AnalyticsService(IMonitoringService monitoring, IUserManagementService users)
    {
        _monitoring = monitoring;
        _users = users;
    }

    public async Task<AnalyticsOverviewDto> OverviewAsync(DateTime? from, DateTime? to)
    {
        var end = to ?? DateTime.UtcNow;
        var start = from ?? end.AddDays(-30);
        if (start > end)
            throw new BadRequestException("'from' must be earlier than 'to'.");
        if ((end - start).TotalDays > 366)
            throw new BadRequestException("The date range cannot exceed 366 days.");

        var transactionResult = await _monitoring.GetTransactionsAsync(null, start, end);
        var transactions = transactionResult.Item1;
        var statuses = transactionResult.Item2;
        var userCounts = await _users.CountsAsync();

        var orders = transactions.Where(t => t.Type == "Order" && t.Amount.HasValue && t.Status != "Cancelled").ToList();

        var byRegion = transactions
            .GroupBy(t => string.IsNullOrWhiteSpace(t.Region) ? "Unknown" : t.Region!)
            .Select(g => new RegionStatDto(
                g.Key, g.Count(),
                g.Where(t => t.Type == "Order" && t.Status != "Cancelled").Sum(t => t.Amount ?? 0m)))
            .OrderByDescending(r => r.Transactions)
            .ToList();

        var byStatus = transactions
            .GroupBy(t => (t.Type, t.Status))
            .Select(g => new StatusBreakdownDto(g.Key.Type, g.Key.Status, g.Count()))
            .OrderBy(s => s.Type).ThenBy(s => s.Status)
            .ToList();

        var perDay = transactions.GroupBy(t => DateOnly.FromDateTime(t.CreatedAt)).ToDictionary(g => g.Key, g => g.Count());
        var daily = new List<DailyCountDto>();
        for (var d = DateOnly.FromDateTime(start); d <= DateOnly.FromDateTime(end); d = d.AddDays(1))
            daily.Add(new DailyCountDto(d, perDay.GetValueOrDefault(d)));

        return new AnalyticsOverviewDto(
            start, end, transactions.Count,
            transactions.GroupBy(t => t.Service.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            transactions.GroupBy(t => t.Type).ToDictionary(g => g.Key, g => g.Count()),
            byStatus, byRegion,
            orders.Sum(t => t.Amount ?? 0m),
            orders.Where(t => t.Status == "Delivered").Sum(t => t.Amount ?? 0m),
            daily, userCounts, statuses);
    }
}
