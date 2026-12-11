using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.Extensions;
using OfficerService.IServices;
using OfficerService.Security;

namespace OfficerService.Controllers;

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

    ///The logged-in officer's dashboard
    [HttpGet]
    public async Task<ActionResult<DashboardResponseDto>> Get() =>
        Ok(await _dashboard.GetOfficerDashboardAsync(User.GetOfficerId()));

    ///Admin service
    [HttpGet("platform-summary")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<PlatformSummaryDto>> PlatformSummary() =>
        Ok(await _dashboard.GetPlatformSummaryAsync());
}
