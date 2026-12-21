using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.AuditLogs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

/// <summary>
/// Read-only append-only audit log endpoint (US-29, BR-15). No create, update, or delete endpoints are exposed.
/// </summary>
[ApiController]
[Authorize(Roles = "Administrator")]
[Route("api/audit-logs")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAuditLogQueryService _auditLogs;

    public AuditLogsController(IAuditLogQueryService auditLogs)
    {
        _auditLogs = auditLogs;
    }

    [HttpGet]
    [ProducesResponseType<PagedAuditLogsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedAuditLogsResponse>> GetPaged(
        [FromQuery] int? userId,
        [FromQuery] string? actionType,
        [FromQuery] string? tableName,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _auditLogs.GetPagedAsync(
            userId,
            actionType,
            tableName,
            fromDate,
            toDate,
            page,
            pageSize,
            cancellationToken));
    }
}
