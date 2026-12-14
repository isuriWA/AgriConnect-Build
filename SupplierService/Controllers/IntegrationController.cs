using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Security;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/integration")]
public class IntegrationController : ControllerBase
{
    private readonly IIntegrationService _integration;
    private readonly IOrderService _orders;

    public IntegrationController(IIntegrationService integration, IOrderService orders)
    {
        _integration = integration;
        _orders = orders;
    }

    ///Farmer pushes a new supply request
    [HttpPost("supply-requests")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<SupplyRequestResponseDto>> ReceiveSupplyRequest(ReceiveSupplyRequestDto dto)
    {
        var (request, created) = await _integration.ReceiveSupplyRequestAsync(dto);
        return created ? StatusCode(StatusCodes.Status201Created, request) : Ok(request);
    }

    ///Farmer pushes a confirmed order
    [HttpPost("orders")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<OrderResponseDto>> ReceiveOrder(ReceiveOrderDto dto)
    {
        var (order, created) = await _integration.ReceiveOrderAsync(dto);
        return created ? StatusCode(StatusCodes.Status201Created, order) : Ok(order);
    }

    ///Farmer cancels an order
    [HttpPost("orders/{sourceOrderId:int}/cancel")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<OrderResponseDto>> CancelOrder(int sourceOrderId, CancelFromFarmerDto dto)
        => Ok(await _orders.CancelFromFarmerAsync(sourceOrderId, dto.Reason));
}
