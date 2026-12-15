using AdminService.Data;
using AdminService.DTOs;
using AdminService.IServices;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

public class DashboardService : IDashboardService
{
    private readonly AdminDbContext _db;
    private readonly IMonitoringService _monitoring;
    private readonly IUserManagementService _users;
    private readonly IAuditService _audit;
    private readonly IPlatformClient _client;

    public DashboardService(
        AdminDbContext db,
        IMonitoringService monitoring,
        IUserManagementService users,
        IAuditService audit,
        IPlatformClient client)
    {
        _db = db;
        _monitoring = monitoring;
        _users = users;
        _audit = audit;
        _client = client;
    }

    public async Task<AdminDashboardDto> GetAsync()
    {
        var services = await _monitoring.HealthAsync();
        var users = await _users.CountsAsync();
        var activeAdmins = await _db.Admins.CountAsync(a => a.IsActive);
        var recentActivity = await _audit.ListAsync(null, null, null, null, 10);
        var farmerActivities = await _client.GetFarmerActivitiesAsync(10);

        var week = await _monitoring.TransactionsAsync(
            null, null, null, null, DateTime.UtcNow.AddDays(-7), DateTime.UtcNow, null, 500);

        return new AdminDashboardDto(
            services,
            users,
            week.Transactions.Count,
            week.Total,
            activeAdmins,
            recentActivity,
            farmerActivities.Success ? farmerActivities.Data ?? [] : []);
    }
}
