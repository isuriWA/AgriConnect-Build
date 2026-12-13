using FarmerService.DTOs;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Farmers")]
[Authorize]
public class FarmersController : ControllerBase
{
    private readonly IFarmerProfileService _farmers;

    public FarmersController(IFarmerProfileService farmers)
    {
        _farmers = farmers;
    }

    /// <summary>Other services (Admin, Officer): list farmers, optionally by region, active status or a search term. Needs the X-Api-Key header.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<IEnumerable<FarmerResponseDto>>> GetAll(
        [FromQuery] string? region, [FromQuery] bool? isActive, [FromQuery] string? search) =>
        Ok(await _farmers.GetAllAsync(region, isActive, search));

    /// <summary>Other services (Admin, Officer): one farmer by id. Needs the X-Api-Key header.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<FarmerResponseDto>> GetById(int id) =>
        Ok(await _farmers.GetByIdAsync(id));

    /// <summary>Update your own profile (name, phone, region, address, farm size, crops).</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<FarmerResponseDto>> Update(int id, UpdateFarmerDto dto) =>
        Ok(await _farmers.UpdateAsync(id, User.GetFarmerId(), dto));

    /// <summary>For the Admin service: activate or deactivate a farmer account. Needs the X-Api-Key header.</summary>
    [HttpPatch("{id:int}/status")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<FarmerResponseDto>> SetStatus(int id, SetFarmerStatusDto dto) =>
        Ok(await _farmers.SetActiveAsync(id, dto.IsActive));
}
