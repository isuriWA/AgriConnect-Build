namespace AdminService.DTOs;

public record StatusBreakdownDto(string Type, string Status, int Count);
public record RegionStatDto(string Region, int Transactions, decimal OrderValue);
public record DailyCountDto(DateOnly Date, int Count);

public record AnalyticsOverviewDto(
    DateTime From, DateTime To, int TotalTransactions,
    IReadOnlyDictionary<string, int> ByService,
    IReadOnlyDictionary<string, int> ByType,
    IReadOnlyList<StatusBreakdownDto> ByStatus,
    IReadOnlyList<RegionStatDto> ByRegion,
    decimal TotalOrderValue,
    decimal DeliveredOrderValue,
    IReadOnlyList<DailyCountDto> Daily,
    IReadOnlyList<ServiceUserCountDto> Users,
    IReadOnlyList<ServiceFetchStatusDto> Services);
