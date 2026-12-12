using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficerService.Data;
using OfficerService.Entities;
using OfficerService.Security;

namespace OfficerService.Controllers;

[ApiController]
[Route("api/admin")]
[Tags("Admin integration")]
[Authorize]
public class AdminController : ControllerBase
{
    private readonly OfficerDbContext _db;

    public AdminController(OfficerDbContext db) => _db = db;

    [HttpGet("summary")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Summary()
    {
        var metrics = new Dictionary<string, decimal>
        {
            ["officers"] = await _db.Officers.CountAsync(),
            ["activeOfficers"] = await _db.Officers.CountAsync(o => o.IsActive),
            ["verifications"] = await _db.VerificationRequests.CountAsync(),
            ["pendingVerifications"] = await _db.VerificationRequests.CountAsync(v => v.Status == VerificationStatus.Pending),
            ["underReview"] = await _db.VerificationRequests.CountAsync(v => v.Status == VerificationStatus.UnderReview),
            ["approved"] = await _db.VerificationRequests.CountAsync(v => v.Status == VerificationStatus.Approved),
            ["rejected"] = await _db.VerificationRequests.CountAsync(v => v.Status == VerificationStatus.Rejected),
            ["failedCallbacks"] = await _db.VerificationRequests.CountAsync(v => v.CallbackStatus == CallbackStatus.Failed),
            ["quotations"] = await _db.Quotations.CountAsync(),
            ["recommendations"] = await _db.Recommendations.CountAsync(),
            ["complianceRecords"] = await _db.ComplianceRecords.CountAsync()
        };
        return Ok(new { service = "Officer", metrics });
    }

    [HttpGet("users")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Users()
    {
        var officers = await _db.Officers.AsNoTracking().OrderBy(o => o.FullName)
            .Select(o => new { id = o.Id, fullName = o.FullName, email = o.Email, phone = o.Phone,
                               region = o.Region, isActive = o.IsActive, createdAt = o.CreatedAt, lastLoginAt = o.LastLoginAt })
            .ToListAsync();
        return Ok(officers);
    }

    public record SetStatusRequest(bool IsActive, string? Reason);

    [HttpPut("users/{id:int}/status")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> SetUserStatus(int id, SetStatusRequest request)
    {
        var officer = await _db.Officers.FindAsync(id);
        if (officer is null) return NotFound(new { error = $"Officer {id} was not found." });

        officer.IsActive = request.IsActive;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("transactions")]
    [AllowAnonymous]
    [ServiceKeyAuth]
    public async Task<IActionResult> Transactions([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var query = _db.VerificationRequests.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(v => v.SubmittedAt >= from.Value);
        if (to.HasValue) query = query.Where(v => v.SubmittedAt <= to.Value);

        var rows = await query.OrderByDescending(v => v.SubmittedAt)
            .Select(v => new { v.Id, v.ReferenceNumber, v.FarmerName, v.Region, v.Status, v.SubmittedAt })
            .ToListAsync();

        return Ok(rows.Select(v => new
        {
            id = v.Id,
            type = "Verification",
            reference = v.ReferenceNumber,
            party = v.FarmerName,
            region = v.Region,
            status = v.Status.ToString(),
            amount = (decimal?)null,
            createdAt = v.SubmittedAt
        }));
    }
}
