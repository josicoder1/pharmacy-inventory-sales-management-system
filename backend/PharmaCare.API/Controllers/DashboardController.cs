using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Administrator")]
public class DashboardController : ControllerBase
{
    private readonly IReportService _service;
    public DashboardController(IReportService service) => _service = service;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await _service.GetDashboardSummaryAsync(ct));
}
