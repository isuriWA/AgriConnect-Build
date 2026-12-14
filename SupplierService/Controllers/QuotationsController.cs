using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/quotations")]
[Authorize(Roles = "Supplier")]
public class QuotationsController : ControllerBase
{
    private readonly IQuotationService _quotations;

    public QuotationsController(IQuotationService quotations) => _quotations = quotations;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<QuotationResponseDto>>> List([FromQuery] QuotationStatus? status)
        => Ok(await _quotations.ListAsync(User.GetSupplierId(), status));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<QuotationResponseDto>> Get(int id)
        => Ok(await _quotations.GetAsync(User.GetSupplierId(), id));

    [HttpPost]
    public async Task<ActionResult<QuotationResponseDto>> Create(CreateQuotationDto dto)
    {
        var created = await _quotations.CreateAsync(User.GetSupplierId(), dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Withdraw a quotation (only while it has not yet been forwarded to the officer).</summary>
    [HttpPost("{id:int}/withdraw")]
    public async Task<ActionResult<QuotationResponseDto>> Withdraw(int id)
        => Ok(await _quotations.WithdrawAsync(User.GetSupplierId(), id));

    /// <summary>Retry pushing a quotation to the officer after a failed attempt.</summary>
    [HttpPost("{id:int}/resend")]
    public async Task<ActionResult<QuotationResponseDto>> Resend(int id)
        => Ok(await _quotations.ResendAsync(User.GetSupplierId(), id));
}
