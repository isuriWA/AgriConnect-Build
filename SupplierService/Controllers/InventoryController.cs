using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.Extensions;
using SupplierService.IServices;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Supplier")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;

    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InventoryItemResponseDto>>> List([FromQuery] bool? lowStockOnly, [FromQuery] string? search)
        => Ok(await _inventory.ListAsync(User.GetSupplierId(), lowStockOnly, search));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InventoryItemResponseDto>> Get(int id)
        => Ok(await _inventory.GetAsync(User.GetSupplierId(), id));

    [HttpPost]
    public async Task<ActionResult<InventoryItemResponseDto>> Create(CreateInventoryItemDto dto)
    {
        var created = await _inventory.CreateAsync(User.GetSupplierId(), dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<InventoryItemResponseDto>> Update(int id, UpdateInventoryItemDto dto)
        => Ok(await _inventory.UpdateAsync(User.GetSupplierId(), id, dto));

    ///Add stock or remove stock
    [HttpPost("{id:int}/adjust")]
    public async Task<ActionResult<InventoryItemResponseDto>> Adjust(int id, StockAdjustmentDto dto)
        => Ok(await _inventory.AdjustStockAsync(User.GetSupplierId(), id, dto));

    ///Stock history 
    [HttpGet("{id:int}/movements")]
    public async Task<ActionResult<IReadOnlyList<StockMovementResponseDto>>> Movements(int id)
        => Ok(await _inventory.MovementsAsync(User.GetSupplierId(), id));
}
