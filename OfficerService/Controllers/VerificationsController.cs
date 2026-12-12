using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.Entities;
using OfficerService.Extensions;
using OfficerService.IServices;
using OfficerService.Security;

namespace OfficerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Verifications")]
[Authorize]
public class VerificationsController : ControllerBase
{
    private readonly IVerificationService _verifications;

    public VerificationsController(IVerificationService verifications)
    {
        _verifications = verifications;
    }

    // Called by the Farmer and Supplier services 

    ///Farmer service: forward a new supply request. It is auto-assigned to an officer in the delivery region.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<VerificationResponseDto>> Create(CreateVerificationDto dto)
    {
        var created = await _verifications.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    ///Supplier service: forward a supplier's quotation for a supply request
    [HttpPost("by-request/{sourceRequestId:int}/quotations")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<VerificationResponseDto>> AddQuotation(int sourceRequestId, AddQuotationDto dto) =>
        Ok(await _verifications.AddQuotationAsync(sourceRequestId, dto));

    ///Checking the verification status of a supply request
    [HttpGet("by-request/{sourceRequestId:int}")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<VerificationResponseDto>> GetBySourceRequest(int sourceRequestId) =>
        Ok(await _verifications.GetBySourceRequestIdAsync(sourceRequestId));


    ///List Verifications
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VerificationResponseDto>>> GetAll(
        [FromQuery] bool mine, [FromQuery] bool unassigned, [FromQuery] VerificationStatus? status,
        [FromQuery] int? farmerId, [FromQuery] bool? overdueOnly)
    {
        int? officerId = mine ? User.GetOfficerId() : null;
        return Ok(await _verifications.GetAllAsync(officerId, unassigned, status, farmerId, overdueOnly));
    }

    ///One verification: the request, all quotations and the compliance checklist
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VerificationResponseDto>> GetById(int id) =>
        Ok(await _verifications.GetByIdAsync(id));

    ///Take assignment of a verification request
    [HttpPatch("{id:int}/claim")]
    public async Task<ActionResult<VerificationResponseDto>> Claim(int id) =>
        Ok(await _verifications.ClaimAsync(id, User.GetOfficerId()));

    ///Hand your verification to another officer
    [HttpPatch("{id:int}/handover")]
    public async Task<ActionResult<VerificationResponseDto>> Handover(int id, HandoverDto dto) =>
        Ok(await _verifications.HandoverAsync(id, User.GetOfficerId(), dto));

    ///Start reviewing the verification request
    [HttpPatch("{id:int}/start-review")]
    public async Task<ActionResult<VerificationResponseDto>> StartReview(int id) =>
        Ok(await _verifications.StartReviewAsync(id, User.GetOfficerId()));

    ///record a compliance checks on the relevant requests
    [HttpPost("{id:int}/checks")]
    public async Task<ActionResult<VerificationResponseDto>> AddCheck(int id, AddComplianceCheckDto dto) =>
        Ok(await _verifications.AddCheckAsync(id, User.GetOfficerId(), dto));

    ///Remove a compliance check
    [HttpDelete("{id:int}/checks/{checkId:int}")]
    public async Task<ActionResult<VerificationResponseDto>> RemoveCheck(int id, int checkId) =>
        Ok(await _verifications.RemoveCheckAsync(id, checkId, User.GetOfficerId()));

    /// verify a quotation's conditions
    [HttpPatch("{id:int}/quotations/{quotationId:int}/suitability")]
    public async Task<ActionResult<VerificationResponseDto>> AssessQuotation(
        int id, int quotationId, AssessQuotationDto dto) =>
        Ok(await _verifications.AssessQuotationAsync(id, quotationId, User.GetOfficerId(), dto));

    /// approve or reject the request and send to the farmer service
    [HttpPatch("{id:int}/decision")]
    public async Task<ActionResult<VerificationResponseDto>> Decide(int id, DecideVerificationDto dto) =>
        Ok(await _verifications.DecideAsync(id, User.GetOfficerId(), dto));

    ///Resend the decision to the Farmer service after a failing
    [HttpPost("{id:int}/resend-decision")]
    public async Task<ActionResult<VerificationResponseDto>> ResendDecision(int id) =>
        Ok(await _verifications.ResendCallbackAsync(id, User.GetOfficerId()));
}
