using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    ///Register a new supplier account
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterSupplierDto dto)
        => StatusCode(StatusCodes.Status201Created, await _auth.RegisterAsync(dto));

    ///Log in
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto) => Ok(await _auth.LoginAsync(dto));

    ///Change supplier's password
    [HttpPost("change-password")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(User.GetSupplierId(), dto);
        return NoContent();
    }
}
