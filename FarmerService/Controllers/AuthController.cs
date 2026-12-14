using FarmerService.Extensions;
using FarmerService.DTOs;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Authentication")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IFarmerProfileService _farmers;

    public AuthController(IAuthService auth, IFarmerProfileService farmers)
    {
        _auth = auth;
        _farmers = farmers;
    }

    /// Register a new farmer. Returns a token, so the farmer is logged in straight away.
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterFarmerDto dto)
    {
        var result = await _auth.RegisterAsync(dto);
        return CreatedAtAction(nameof(Me), result);
    }

    ///Log in with email and password. Send the returned token as "Authorization: Bearer {token}".
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto) =>
        Ok(await _auth.LoginAsync(dto));

    /// The logged-in farmer's own profile
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<FarmerResponseDto>> Me() =>
        Ok(await _farmers.GetByIdAsync(User.GetFarmerId()));

    ///Change the logged-in farmer's password.
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(User.GetFarmerId(), dto);
        return NoContent();
    }
}
