using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

[ApiController]
[Route("api/monitoring")]
[Authorize(Roles = "Admin")]
public class MonitoringController : ControllerBase
{
    private readonly IMonitoringService _monitoring;

    public MonitoringController(IMonitoringService monitoring) => _monitoring = monitoring;

    [HttpGet("health")]
    public async Task<ActionResult<IReadOnlyList<ServiceSummaryDto>>> Health() => Ok(await _monitoring.HealthAsync());

    ///Platform transactions (supply requests, verifications, quotations, orders) 
    [HttpGet("transactions")]
    public async Task<ActionResult<TransactionListResponseDto>> Transactions(
        [FromQuery] PlatformService? service, [FromQuery] string? type, [FromQuery] string? status,
        [FromQuery] string? region, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? search, [FromQuery] int limit = 100)
        => Ok(await _monitoring.TransactionsAsync(service, type, status, region, from, to, search, limit));
}
