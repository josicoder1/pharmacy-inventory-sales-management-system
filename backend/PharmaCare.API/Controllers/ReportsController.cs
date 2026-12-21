using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ExportControllerBase
{
    private readonly IReportService _service;
    public ReportsController(IReportService service) => _service = service;

    [HttpGet("daily-sales")]
    [Authorize(Roles = "Administrator,Pharmacist")]
    public async Task<IActionResult> DailySales([FromQuery] DateOnly? date, [FromQuery] string? export, CancellationToken ct)
        => Respond(await _service.GetDailySalesAsync(date, ct), export, ExportMappers.DailySales, "daily-sales");

    [HttpGet("monthly-sales")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> MonthlySales([FromQuery] int? year, [FromQuery] int? month, [FromQuery] string? export, CancellationToken ct)
    {
        var now = AppClock.Now;
        return Respond(await _service.GetMonthlySalesAsync(year ?? now.Year, month ?? now.Month, ct),
            export, ExportMappers.MonthlySales, "monthly-sales");
    }

    [HttpGet("stock-value")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> StockValue([FromQuery] int? categoryId, [FromQuery] string? export, CancellationToken ct)
        => Respond(await _service.GetStockValueAsync(categoryId, ct), export, ExportMappers.StockValue, "stock-value");

    [HttpGet("purchases")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Purchases([FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate,
        [FromQuery] string? export, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(AppClock.Now);
        var from = fromDate ?? new DateOnly(today.Year, today.Month, 1);
        var to = toDate ?? today;
        return Respond(await _service.GetPurchasesAsync(from, to, ct), export, ExportMappers.Purchases, "purchases");
    }

    [HttpGet("my-shift-summary")]
    [Authorize(Roles = "Cashier")]
    public async Task<IActionResult> MyShiftSummary([FromQuery] DateOnly? date, CancellationToken ct)
        => Ok(await _service.GetMyShiftSummaryAsync(date, ct));
}
