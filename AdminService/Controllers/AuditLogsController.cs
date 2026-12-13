using AdminService.DTOs;
using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditService _audit;

    public AuditLogsController(IAuditService audit) => _audit = audit;

    ///Administrative actions
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditLogResponseDto>>> List(
        [FromQuery] string? action, [FromQuery] string? targetService,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int limit = 100)
        => Ok(await _audit.ListAsync(action, targetService, from, to, limit));
}
