using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AdminService.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _users;

    public UsersController(IUserManagementService users) => _users = users;

    ///Farmers, officers and suppliers from every service
    [HttpGet]
    public async Task<ActionResult<UserListResponseDto>> List(
        [FromQuery] PlatformService? service, [FromQuery] bool? isActive, [FromQuery] string? search)
        => Ok(await _users.ListAsync(service, isActive, search));

    ///active and inactive accounts
    [HttpGet("counts")]
    public async Task<ActionResult<IReadOnlyList<ServiceUserCountDto>>> Counts() => Ok(await _users.CountsAsync());

    ///Activate or deactivate a user account 
    [HttpPut("{service}/{id:int}/status")]
    public async Task<ActionResult<UserStatusResultDto>> SetStatus(PlatformService service, int id, SetStatusDto dto)
        => Ok(await _users.SetStatusAsync(
            int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value),
            User.Identity?.Name ?? string.Empty,
            service, id, dto));
}
