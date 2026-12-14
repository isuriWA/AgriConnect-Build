using FarmerService.DTOs;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    /// <summary>The logged-in farmer's dashboard: request, order and listing stats, items needing action, and latest officer recommendations.</summary>
    [HttpGet]
    public async Task<ActionResult<FarmerDashboardResponseDto>> Get() =>
        Ok(await _dashboard.GetFarmerDashboardAsync(User.GetFarmerId()));

    /// <summary>Admin service: platform-wide farmer, request, order and marketplace numbers. Needs the X-Api-Key header.</summary>
    [HttpGet("platform-summary")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<PlatformSummaryDto>> PlatformSummary() =>
        Ok(await _dashboard.GetPlatformSummaryAsync());
}
