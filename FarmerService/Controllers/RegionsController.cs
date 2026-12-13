using FarmerService.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Regions")]
public class RegionsController : ControllerBase
{
    /// <summary>The 25 districts accepted wherever a region is asked for. Use this to fill a dropdown.</summary>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<IReadOnlyList<string>> GetAll() => Ok(SriLankaDistricts.All);
}