using AdminService.DTOs;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize(Roles = "Admin")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public AnalyticsController(IAnalyticsService analytics) => _analytics = analytics;

    ///Transactions by service, type, status and region, order value and a daily trend
    [HttpGet("overview")]
    public async Task<ActionResult<AnalyticsOverviewDto>> Overview([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        => Ok(await _analytics.OverviewAsync(from, to));
}
