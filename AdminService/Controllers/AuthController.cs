using AdminService.DTOs;
using AdminService.Extensions;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IAdminAccountService _admins;

    public AuthController(IAuthService auth, IAdminAccountService admins)
    {
        _auth = auth;
        _admins = admins;
    }

    ///Log in with email and password 
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto) => Ok(await _auth.LoginAsync(dto));

    ///The logged-in admin's profile
    [HttpGet("me")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdminResponseDto>> Me() => Ok(await _admins.GetAsync(User.GetAdminId()));

    [HttpPost("change-password")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(User.GetAdminId(), dto);
        return NoContent();
    }
}