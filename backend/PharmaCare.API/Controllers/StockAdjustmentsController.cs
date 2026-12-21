using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize(Roles = "Administrator,Pharmacist")]
[Route("api/stock-adjustments")]
public sealed class StockAdjustmentsController : ControllerBase
{
    private readonly IStockAdjustmentService _stockAdjustments;

    public StockAdjustmentsController(
        IStockAdjustmentService stockAdjustments)
    {
        _stockAdjustments = stockAdjustments;
    }

    // GET: api/stock-adjustments
    // View stock adjustment history.
    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<StockAdjustmentResponse>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StockAdjustmentResponse>>> GetHistory(
        CancellationToken cancellationToken)
    {
        var history = await _stockAdjustments.GetHistoryAsync(
            cancellationToken);

        return Ok(history);
    }

    // POST: api/stock-adjustments
    // Create a stock adjustment or write-off.
    [HttpPost]
    [ProducesResponseType(
        typeof(StockAdjustmentResponse),
        StatusCodes.Status201Created)]
    public async Task<ActionResult<StockAdjustmentResponse>> Create(
        [FromBody] CreateStockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var adjustment = await _stockAdjustments.CreateAsync(
            request,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            adjustment);
    }
}
