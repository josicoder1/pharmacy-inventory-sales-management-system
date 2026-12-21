using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/alerts")]
[Authorize(Roles = "Administrator,Pharmacist")]
public class AlertsController : ExportControllerBase
{
    private readonly IAlertService _service;
    public AlertsController(IAlertService service) => _service = service;

    [HttpGet("low-stock")]
    public async Task<IActionResult> LowStock([FromQuery] string? export, CancellationToken ct)
        => Respond(await _service.GetLowStockAsync(ct), export, ExportMappers.LowStock, "low-stock-reorder-list");

    [HttpGet("expiry")]
    public async Task<IActionResult> Expiry([FromQuery] string? export, CancellationToken ct)
        => Respond(await _service.GetExpiryAsync(ct), export, ExportMappers.Expiry, "expiry-alerts");
}
