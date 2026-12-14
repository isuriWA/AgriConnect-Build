using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.Entities;
using SupplierService.Security;

namespace SupplierService.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize]
public class AdminController : ControllerBase
{
    private readonly SupplierDbContext _db;

    public AdminController(SupplierDbContext db) => _db = db;

    [HttpGet("summary")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Summary()
    {
        var metrics = new Dictionary<string, decimal>
        {
            ["suppliers"] = await _db.Suppliers.CountAsync(),
            ["activeSuppliers"] = await _db.Suppliers.CountAsync(s => s.IsActive),
            ["inventoryItems"] = await _db.InventoryItems.CountAsync(),
            ["lowStockItems"] = await _db.InventoryItems.CountAsync(i => i.IsActive && i.QuantityInStock <= i.ReorderLevel),
            ["supplyRequests"] = await _db.SupplyRequests.CountAsync(),
            ["openRequests"] = await _db.SupplyRequests.CountAsync(r => r.Status == SupplyRequestStatus.Open),
            ["quotations"] = await _db.Quotations.CountAsync(),
            ["orders"] = await _db.Orders.CountAsync(),
            ["deliveredOrders"] = await _db.Orders.CountAsync(o => o.Status == DeliveryStatus.Delivered),
            ["failedOfficerSyncs"] = await _db.Quotations.CountAsync(q => q.OfficerSyncStatus == CallbackStatus.Failed),
            ["failedFarmerSyncs"] = await _db.Orders.CountAsync(o => o.FarmerSyncStatus == CallbackStatus.Failed),
            ["orderValue"] = await _db.Orders.Where(o => o.Status != DeliveryStatus.Cancelled).SumAsync(o => (decimal?)o.TotalPrice) ?? 0m
        };
        return Ok(new { service = "Supplier", metrics });
    }

    [HttpGet("users")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Users()
    {
        var suppliers = await _db.Suppliers.AsNoTracking().Include(s => s.Regions).OrderBy(s => s.CompanyName).ToListAsync();
        return Ok(suppliers.Select(s => new
        {
            id = s.Id,
            fullName = s.CompanyName,
            email = s.Email,
            phone = s.Phone,
            region = string.Join(", ", s.Regions.Select(r => r.District).OrderBy(d => d)),
            isActive = s.IsActive,
            createdAt = s.CreatedAt,
            lastLoginAt = s.LastLoginAt
        }));
    }

    public record SetStatusRequest(bool IsActive, string? Reason);

    [HttpPut("users/{id:int}/status")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> SetUserStatus(int id, SetStatusRequest request)
    {
        var supplier = await _db.Suppliers.FindAsync(id);
        if (supplier is null) return NotFound(new { error = $"Supplier {id} was not found." });

        supplier.IsActive = request.IsActive;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("transactions")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Transactions([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var orderQuery = _db.Orders.AsNoTracking().AsQueryable();
        var quoteQuery = _db.Quotations.AsNoTracking().AsQueryable();
        if (from.HasValue) { orderQuery = orderQuery.Where(o => o.CreatedAt >= from.Value); quoteQuery = quoteQuery.Where(q => q.CreatedAt >= from.Value); }
        if (to.HasValue) { orderQuery = orderQuery.Where(o => o.CreatedAt <= to.Value); quoteQuery = quoteQuery.Where(q => q.CreatedAt <= to.Value); }

        var orders = await orderQuery
            .Select(o => new { o.Id, o.FarmerName, Region = o.SupplyRequest!.Region, o.Status, o.TotalPrice, o.CreatedAt })
            .ToListAsync();
        var quotes = await quoteQuery
            .Select(q => new { q.Id, Supplier = q.Supplier!.CompanyName, Region = q.SupplyRequest!.Region,
                               q.Status, q.UnitPrice, q.QuantityOffered, q.CreatedAt })
            .ToListAsync();

        var result = orders.Select(o => new
            {
                id = o.Id, type = "Order", reference = $"ORD-{o.Id}", party = o.FarmerName, region = o.Region,
                status = o.Status.ToString(), amount = (decimal?)o.TotalPrice, createdAt = o.CreatedAt
            })
            .Concat(quotes.Select(q => new
            {
                id = q.Id, type = "Quotation", reference = $"QUO-{q.Id}", party = q.Supplier, region = q.Region,
                status = q.Status.ToString(), amount = (decimal?)(q.UnitPrice * q.QuantityOffered), createdAt = q.CreatedAt
            }))
            .OrderByDescending(t => t.createdAt);

        return Ok(result);
    }
}
