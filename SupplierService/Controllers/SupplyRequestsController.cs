using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;
using SupplierService.Security;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/supply-requests")]
[Authorize(Roles = "Supplier")]
public class SupplyRequestsController : ControllerBase
{
    private readonly ISupplyRequestService _requests;
    private readonly IIntegrationService _integration;

    public SupplyRequestsController(ISupplyRequestService requests, IIntegrationService integration)
    {
        _requests = requests;
        _integration = integration;
    }

    /// <summary>FarmerService: a new supply request (Farmer's own payload format). Safe to send twice.</summary>
    [HttpPost("incoming")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<SupplyRequestResponseDto>> Incoming(FarmerNewRequestDto dto)
    {
        var (request, created) = await _integration.ReceiveSupplyRequestAsync(new ReceiveSupplyRequestDto
        {
            SourceRequestId = dto.SourceRequestId,
            ReferenceNumber = dto.ReferenceNumber,
            FarmerName = dto.FarmerName,
            Region = dto.Region,
            ItemName = dto.ItemName,
            Quantity = dto.Quantity,
            Unit = "kg",
            DeliveryLocation = dto.DeliveryLocation,
            PreferredDeliveryDate = dto.PreferredDate
        });
        return created ? StatusCode(StatusCodes.Status201Created, request) : Ok(request);
    }

    /// <summary>Farmer supply requests in the districts this supplier serves.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplyRequestResponseDto>>> List(
        [FromQuery] SupplyRequestStatus? status, [FromQuery] bool onlyUnquoted = false)
        => Ok(await _requests.ListAsync(User.GetSupplierId(), status, onlyUnquoted));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplyRequestResponseDto>> Get(int id)
        => Ok(await _requests.GetAsync(User.GetSupplierId(), id));
}
