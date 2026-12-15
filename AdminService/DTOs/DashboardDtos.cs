namespace AdminService.DTOs;

public record AdminDashboardDto(
    IReadOnlyList<ServiceSummaryDto> Services,
    IReadOnlyList<ServiceUserCountDto> Users,
    int TransactionsLast7Days,
    int TotalTransactions,
    int ActiveAdmins,
    IReadOnlyList<AuditLogResponseDto> RecentActivity,
    IReadOnlyList<RemoteFarmerActivity> RecentFarmerActivity);
