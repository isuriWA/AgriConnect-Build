using FarmerService.Data;
using FarmerService.Entities;
using FarmerService.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Controllers;

/// <summary>Endpoints for the Admin service only (server to server, X-Api-Key = ServiceAuth:ApiKey).</summary>
[ApiController]
[Route("api/admin")]
[AllowAnonymous]
[ServiceKeyAuth]
public class AdminController : ControllerBase
{
    private readonly FarmerDbContext _db;

    public AdminController(FarmerDbContext db) => _db = db;

    public record SetStatusDto(bool IsActive, string? Reason);

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var metrics = new Dictionary<string, int>
        {
            ["farmers"] = await _db.Farmers.CountAsync(),
            ["activeFarmers"] = await _db.Farmers.CountAsync(f => f.IsActive),
            ["supplyRequests"] = await _db.SupplyRequests.CountAsync(),
            ["openRequests"] = await _db.SupplyRequests.CountAsync(r =>
                r.Status == SupplyRequestStatus.Submitted ||
                r.Status == SupplyRequestStatus.UnderVerification ||
                r.Status == SupplyRequestStatus.Approved),
            ["orders"] = await _db.Orders.CountAsync(),
            ["deliveredOrders"] = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Delivered),
            ["cropListings"] = await _db.CropListings.CountAsync()
        };
        return Ok(new { service = "Farmer", metrics });
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        var users = await _db.Farmers.AsNoTracking()
            .OrderBy(f => f.Id)
            .Select(f => new
            {
                id = f.Id, fullName = f.FullName, email = f.Email, phone = f.Phone,
                region = f.Region, isActive = f.IsActive, createdAt = f.CreatedAt, lastLoginAt = f.LastLoginAt
            }).ToListAsync();
        return Ok(users);
    }

    [HttpPut("users/{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetStatusDto dto)
    {
        var farmer = await _db.Farmers.FindAsync(id);
        if (farmer is null) return NotFound();
        farmer.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions(DateTime? from, DateTime? to)
    {
        var requests = _db.SupplyRequests.AsNoTracking().Include(r => r.Farmer).AsQueryable();
        var orders = _db.Orders.AsNoTracking().Include(o => o.Farmer).AsQueryable();
        if (from.HasValue) { requests = requests.Where(r => r.CreatedAt >= from); orders = orders.Where(o => o.ConfirmedAt >= from); }
        if (to.HasValue) { var end = to.Value.Date.AddDays(1); requests = requests.Where(r => r.CreatedAt < end); orders = orders.Where(o => o.ConfirmedAt < end); }

        var reqRows = (await requests.ToListAsync()).Select(r => new
        {
            id = r.Id, type = "SupplyRequest", reference = r.ReferenceNumber,
            party = r.Farmer?.FullName ?? "", region = r.Region, status = r.Status.ToString(),
            amount = (decimal?)null, createdAt = r.CreatedAt
        });
        var ordRows = (await orders.ToListAsync()).Select(o => new
        {
            id = o.Id, type = "Order", reference = o.OrderNumber,
            party = o.Farmer?.FullName ?? "", region = o.DeliveryLocation, status = o.Status.ToString(),
            amount = (decimal?)o.TotalPrice, createdAt = o.ConfirmedAt
        });
        return Ok(reqRows.Concat(ordRows).OrderByDescending(x => x.createdAt));
    }
}
