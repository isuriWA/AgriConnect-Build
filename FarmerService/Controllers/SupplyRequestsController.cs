using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.Extensions;
using FarmerService.IServices;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

[ApiController]
[Route("api/supply-requests")]
[Tags("Supply Requests")]
[Authorize]
public class SupplyRequestsController : ControllerBase
{
    private readonly ISupplyRequestService _requests;

    public SupplyRequestsController(ISupplyRequestService requests)
    {
        _requests = requests;
    }

    // =====================================================================
    // Called by the Officer and Supplier services (server to server, X-Api-Key)
    // =====================================================================

    /// <summary>
    /// Officer service: the officer's decision and the approved quotations. Safe to receive twice.
    /// The Officer service's DecisionPath must point here.
    /// </summary>
    [HttpPost("{sourceRequestId:int}/verification-result")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<SupplyRequestResponseDto>> ReceiveVerificationResult(
        int sourceRequestId, VerificationResultDto dto) =>
        Ok(await _requests.ReceiveVerificationResultAsync(sourceRequestId, dto));

    /// <summary>Supplier service: requests waiting for quotations, soonest preferred date first. Filter by region (district) or item name.</summary>
    [HttpGet("open")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<IEnumerable<OpenSupplyRequestDto>>> GetOpen(
        [FromQuery] string? region, [FromQuery] string? itemName) =>
        Ok(await _requests.GetOpenForSuppliersAsync(region, itemName));

    // =====================================================================
    // Farmer screens (JWT)
    // =====================================================================

    /// <summary>Submit a supply request. It is sent to the Officer service and announced to suppliers. If that fails, the request is kept and can be resent.</summary>
    [HttpPost]
    public async Task<ActionResult<SupplyRequestResponseDto>> Create(CreateSupplyRequestDto dto)
    {
        var created = await _requests.CreateAsync(User.GetFarmerId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Your supply requests, newest first. Filter by status.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SupplyRequestResponseDto>>> GetAll([FromQuery] SupplyRequestStatus? status) =>
        Ok(await _requests.GetAllAsync(User.GetFarmerId(), status));

    /// <summary>One of your supply requests, with its approved quotations once the officer has decided.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplyRequestResponseDto>> GetById(int id) =>
        Ok(await _requests.GetByIdAsync(id, User.GetFarmerId()));

    /// <summary>Edit a request. Only possible before it has reached the Officer service.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SupplyRequestResponseDto>> Update(int id, UpdateSupplyRequestDto dto) =>
        Ok(await _requests.UpdateAsync(id, User.GetFarmerId(), dto));

    /// <summary>Cancel a request that has not been ordered against yet.</summary>
    [HttpPatch("{id:int}/cancel")]
    public async Task<ActionResult<SupplyRequestResponseDto>> Cancel(int id) =>
        Ok(await _requests.CancelAsync(id, User.GetFarmerId()));

    /// <summary>Retry sending the request to the Officer service and the suppliers after a failed delivery.</summary>
    [HttpPost("{id:int}/resend")]
    public async Task<ActionResult<SupplyRequestResponseDto>> Resend(int id) =>
        Ok(await _requests.ResendAsync(id, User.GetFarmerId()));

    /// <summary>Compare: the quotations the officer approved, cheapest first.</summary>
    [HttpGet("{id:int}/quotations")]
    public async Task<ActionResult<IEnumerable<ApprovedQuotationDto>>> GetQuotations(int id) =>
        Ok(await _requests.GetQuotationsAsync(id, User.GetFarmerId()));

    /// <summary>Ask the Officer service where this request stands right now.</summary>
    [HttpGet("{id:int}/verification-status")]
    public async Task<ActionResult<OfficerVerificationStatusDto>> GetVerificationStatus(int id) =>
        Ok(await _requests.GetVerificationStatusAsync(id, User.GetFarmerId()));
}
