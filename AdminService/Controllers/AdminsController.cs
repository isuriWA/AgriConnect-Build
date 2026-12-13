using AdminService.DTOs;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AdminService.Controllers;

[ApiController]
[Route("api/admins")]
[Authorize(Roles = "Admin")]
public class AdminsController : ControllerBase
{
    private readonly IAdminAccountService _admins;

    public AdminsController(IAdminAccountService admins) => _admins = admins;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminResponseDto>>> List() => Ok(await _admins.ListAsync());

    ///Create another administrator account
    [HttpPost]
    public async Task<ActionResult<AdminResponseDto>> Create(CreateAdminDto dto)
        => StatusCode(StatusCodes.Status201Created, await _admins.CreateAsync(int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value), User.Identity!.Name!, dto));

    ///Activate or deactivate an admin account
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<AdminResponseDto>> SetStatus(int id, SetStatusDto dto)
        => Ok(await _admins.SetStatusAsync(int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value), User.Identity!.Name!, id, dto.IsActive!.Value));
}
