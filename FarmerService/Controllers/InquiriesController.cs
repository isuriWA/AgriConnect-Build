using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Inquiries")]
[Authorize]
public class InquiriesController : ControllerBase
{
    private readonly IInquiryService _inquiries;

    public InquiriesController(IInquiryService inquiries)
    {
        _inquiries = inquiries;
    }

    /// <summary>Buyers and suppliers: contact the farmer about a listing. Needs the X-Api-Key header and an email or phone number.</summary>
    [HttpPost("~/api/crop-listings/{listingId:int}/inquiries")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<InquiryResponseDto>> Create(int listingId, CreateInquiryDto dto)
    {
        var created = await _inquiries.CreateAsync(listingId, dto);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Messages sent to you, newest first. Filter by listing or status.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InquiryResponseDto>>> GetAll(
        [FromQuery] int? listingId, [FromQuery] InquiryStatus? status) =>
        Ok(await _inquiries.GetForFarmerAsync(User.GetFarmerId(), listingId, status));

    /// <summary>One inquiry sent to you.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<InquiryResponseDto>> GetById(int id) =>
        Ok(await _inquiries.GetByIdAsync(id, User.GetFarmerId()));

    /// <summary>Mark an inquiry as read.</summary>
    [HttpPatch("{id:int}/read")]
    public async Task<ActionResult<InquiryResponseDto>> MarkRead(int id) =>
        Ok(await _inquiries.MarkReadAsync(id, User.GetFarmerId()));

    /// <summary>Write your reply to an inquiry. It is stored with the inquiry.</summary>
    [HttpPost("{id:int}/reply")]
    public async Task<ActionResult<InquiryResponseDto>> Reply(int id, ReplyInquiryDto dto) =>
        Ok(await _inquiries.ReplyAsync(id, User.GetFarmerId(), dto));
}
