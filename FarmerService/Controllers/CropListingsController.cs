using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/crop-listings")]
[Tags("Crop Listings")]
[Authorize]
public class CropListingsController : ControllerBase
{
    private readonly ICropListingService _listings;

    public CropListingsController(ICropListingService listings)
    {
        _listings = listings;
    }

    // =====================================================================
    // Marketplace browsing for buyers and suppliers (server to server, X-Api-Key)
    // =====================================================================

    /// <summary>Buyers and suppliers: browse active listings that are still on offer. Filter by crop name, region (district) and price per unit.</summary>
    [HttpGet("browse")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<IEnumerable<CropListingResponseDto>>> Browse(
        [FromQuery] string? cropName, [FromQuery] string? region,
        [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice) =>
        Ok(await _listings.BrowseAsync(cropName, region, minPrice, maxPrice));

    /// <summary>Buyers and suppliers: one listing. To contact the farmer, POST to /api/crop-listings/{id}/inquiries.</summary>
    [HttpGet("browse/{id:int}")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<CropListingResponseDto>> BrowseById(int id) =>
        Ok(await _listings.GetByIdAsync(id));

    // =====================================================================
    // Farmer screens (JWT)
    // =====================================================================

    /// <summary>Publish a harvested crop for sale.</summary>
    [HttpPost]
    public async Task<ActionResult<CropListingResponseDto>> Create(CreateCropListingDto dto)
    {
        var created = await _listings.CreateAsync(User.GetFarmerId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Your own listings, newest first. Filter by status.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CropListingResponseDto>>> GetMine([FromQuery] ListingStatus? status) =>
        Ok(await _listings.GetMineAsync(User.GetFarmerId(), status));

    /// <summary>One listing. Inquiry counts are shown only on your own listings.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CropListingResponseDto>> GetById(int id) =>
        Ok(await _listings.GetByIdAsync(id, User.GetFarmerId()));

    /// <summary>Edit one of your active listings.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CropListingResponseDto>> Update(int id, UpdateCropListingDto dto) =>
        Ok(await _listings.UpdateAsync(id, User.GetFarmerId(), dto));

    /// <summary>Mark a listing Sold, Withdrawn, or Active again (not possible once Sold).</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<CropListingResponseDto>> SetStatus(int id, SetListingStatusDto dto) =>
        Ok(await _listings.SetStatusAsync(id, User.GetFarmerId(), dto.Status));

    /// <summary>Delete a listing that has no inquiries. Otherwise withdraw it.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _listings.DeleteAsync(id, User.GetFarmerId());
        return NoContent();
    }
}
