using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.StockReceipts;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/stock-receipts")]
[Authorize(Roles = "Administrator,Pharmacist")]
public class StockReceiptsController : ControllerBase
{
    private readonly IStockReceiptService _stockReceiptService;

    public StockReceiptsController(IStockReceiptService stockReceiptService)
    {
        _stockReceiptService = stockReceiptService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StockReceiptSummaryDto>>> GetAll(
        [FromQuery] int? supplierId,
        [FromQuery] int? purchaseOrderId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var items = await _stockReceiptService.GetAllAsync(supplierId, purchaseOrderId, fromDate, toDate, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StockReceiptDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _stockReceiptService.GetByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<StockReceiptDetailDto>> Create(
        [FromBody] CreateStockReceiptRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _stockReceiptService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.StockReceiptId }, created);
    }
}
