using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/sales")]
public sealed class SalesController : ControllerBase
{
    private readonly ISalesService _sales;

    public SalesController(ISalesService sales)
    {
        _sales = sales;
    }

    [HttpGet("{saleId:int}/receipt")]
    [ProducesResponseType<SaleReceiptResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaleReceiptResponse>> GetReceipt(
        int saleId,
        [FromQuery] bool reprint,
        CancellationToken cancellationToken)
    {
        return Ok(await _sales.GetReceiptAsync(saleId, reprint, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<SaleResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SaleResponse>> Create(
        CreateSaleRequest request,
        CancellationToken cancellationToken)
    {
        var sale = await _sales.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetReceipt), new { saleId = sale.SaleId }, sale);
    }
}
