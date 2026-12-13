using FarmerService.DTOs;
using FarmerService.Extensions;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Recommendations")]
[Authorize]
public class RecommendationsController : ControllerBase
{
    private readonly IRecommendationService _recommendations;

    public RecommendationsController(IRecommendationService recommendations)
    {
        _recommendations = recommendations;
    }

    /// <summary>Advice agriculture officers have written for you, newest first. Read live from the Officer service (502 if it is unreachable).</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OfficerRecommendationDto>>> GetMine() =>
        Ok(await _recommendations.GetForFarmerAsync(User.GetFarmerId()));
}
