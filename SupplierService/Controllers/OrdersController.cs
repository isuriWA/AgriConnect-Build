using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.Entities;
using SupplierService.Extensions;
using SupplierService.IServices;
using SupplierService.Security;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Supplier")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IIntegrationService _integration;

    public OrdersController(IOrderService orders, IIntegrationService integration)
    {
        _orders = orders;
        _integration = integration;
    }

    ///FarmerService: a confirmed order 
    [HttpPost("incoming")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<OrderResponseDto>> Incoming(FarmerOrderDto dto)
    {
        var (order, created) = await _integration.ReceiveOrderAsync(new ReceiveOrderDto
        {
            SourceOrderId = dto.OrderId,
            SourceQuotationId = dto.SourceQuotationId
        });
        return created ? StatusCode(StatusCodes.Status201Created, order) : Ok(order);
    }
 
    [HttpPost("{sourceOrderId:int}/cancelled")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<OrderResponseDto>> CancelledByFarmer(int sourceOrderId, FarmerOrderCancelledDto dto)
        => Ok(await _orders.CancelFromFarmerAsync(sourceOrderId, "Cancelled by farmer"));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponseDto>>> List([FromQuery] DeliveryStatus? status)
        => Ok(await _orders.ListAsync(User.GetSupplierId(), status));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponseDto>> Get(int id)
        => Ok(await _orders.GetAsync(User.GetSupplierId(), id));

    ///Move the order forward
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<OrderResponseDto>> UpdateStatus(int id, UpdateDeliveryStatusDto dto)
        => Ok(await _orders.UpdateStatusAsync(User.GetSupplierId(), id, dto));

    ///Cancel an undelivered order
    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<OrderResponseDto>> Cancel(int id, CancelOrderDto dto)
        => Ok(await _orders.CancelAsync(User.GetSupplierId(), id, dto));

    [HttpPost("{id:int}/resend")]
    public async Task<ActionResult<OrderResponseDto>> Resend(int id)
        => Ok(await _orders.ResendAsync(User.GetSupplierId(), id));
}
