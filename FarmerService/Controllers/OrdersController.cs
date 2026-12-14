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
[Tags("Orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders)
    {
        _orders = orders;
    }

    // =====================================================================
    // Called by the Supplier service (server to server, X-Api-Key)
    // =====================================================================

    /// <summary>Supplier service: report delivery progress (InTransit or Delivered). Safe to send twice.</summary>
    [HttpPatch("{id:int}/delivery-status")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<ActionResult<OrderResponseDto>> UpdateDeliveryStatus(int id, UpdateDeliveryStatusDto dto) =>
        Ok(await _orders.UpdateDeliveryStatusAsync(id, dto));

    // =====================================================================
    // Farmer screens (JWT)
    // =====================================================================

    /// <summary>Confirm the order: choose one of the approved quotations of an approved supply request. The supplier is then notified.</summary>
    [HttpPost("~/api/supply-requests/{supplyRequestId:int}/confirm-order")]
    public async Task<ActionResult<OrderResponseDto>> Confirm(int supplyRequestId, ConfirmOrderDto dto)
    {
        var created = await _orders.ConfirmAsync(User.GetFarmerId(), supplyRequestId, dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Your orders, newest first. Filter by status.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetAll([FromQuery] OrderStatus? status) =>
        Ok(await _orders.GetAllAsync(User.GetFarmerId(), status));

    /// <summary>One of your orders, including its delivery status.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponseDto>> GetById(int id) =>
        Ok(await _orders.GetByIdAsync(id, User.GetFarmerId()));

    /// <summary>Cancel an order. Only possible before the supplier starts delivery.</summary>
    [HttpPatch("{id:int}/cancel")]
    public async Task<ActionResult<OrderResponseDto>> Cancel(int id) =>
        Ok(await _orders.CancelAsync(id, User.GetFarmerId()));

    /// <summary>Retry telling the supplier about the order after a failed delivery.</summary>
    [HttpPost("{id:int}/resend-to-supplier")]
    public async Task<ActionResult<OrderResponseDto>> ResendToSupplier(int id) =>
        Ok(await _orders.ResendToSupplierAsync(id, User.GetFarmerId()));
}
