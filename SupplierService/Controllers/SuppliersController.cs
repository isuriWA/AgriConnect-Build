using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.Constants;
using SupplierService.DTOs;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/suppliers")]
[Authorize(Roles = "Supplier")]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierProfileService _profile;

    public SuppliersController(ISupplierProfileService profile) => _profile = profile;

        [HttpGet("me")]
    public async Task<ActionResult<SupplierResponseDto>> GetMe() => Ok(await _profile.GetAsync(User.GetSupplierId()));

    [HttpPut("me")]
    public async Task<ActionResult<SupplierResponseDto>> UpdateMe(UpdateSupplierDto dto)
        => Ok(await _profile.UpdateAsync(User.GetSupplierId(), dto));

        [HttpPut("me/districts")]
    public async Task<ActionResult<SupplierResponseDto>> UpdateDistricts(UpdateDistrictsDto dto)
        => Ok(await _profile.UpdateDistrictsAsync(User.GetSupplierId(), dto));

        [HttpGet("districts")]
    [AllowAnonymous]
    public ActionResult<IEnumerable<string>> Districts() => Ok(SriLankaDistricts.All);
}
