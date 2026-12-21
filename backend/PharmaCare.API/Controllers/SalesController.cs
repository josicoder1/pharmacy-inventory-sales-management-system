using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/sales")]
public sealed class SalesController(ISalesService sales) : ControllerBase
{
    private readonly ISalesService _sales = sales;

    [HttpGet]
    [Authorize(Roles = "Administrator,Pharmacist,Cashier")]
    [ProducesResponseType<IReadOnlyList<SaleSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SaleSummaryResponse>>> GetAll(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int? cashierUserId,
        [FromQuery] string? status,
        [FromQuery] string? receiptNumber,
        CancellationToken cancellationToken)
    {
        return Ok(await _sales.GetAllAsync(fromDate, toDate, cashierUserId, status, receiptNumber, cancellationToken));
    }

    [HttpGet("{saleId:int}")]
    [Authorize(Roles = "Administrator,Pharmacist,Cashier")]
    [ProducesResponseType<SaleDetailFullResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDetailFullResponse>> GetById(
        int saleId,
        CancellationToken cancellationToken)
    {
        return Ok(await _sales.GetByIdAsync(saleId, cancellationToken));
    }

    [HttpGet("{saleId:int}/receipt")]
    [Authorize(Roles = "Administrator,Pharmacist,Cashier")]
    [ProducesResponseType<SaleReceiptResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleReceiptResponse>> GetReceipt(
        int saleId,
        [FromQuery] bool reprint,
        CancellationToken cancellationToken)
    {
        return Ok(await _sales.GetReceiptAsync(saleId, reprint, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Pharmacist,Cashier")]
    [ProducesResponseType<SaleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SaleResponse>> Create(
        CreateSaleRequest request,
        CancellationToken cancellationToken)
    {
        var sale = await _sales.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { saleId = sale.SaleId }, sale);
    }

    [HttpPost("{saleId:int}/cancel")]
    [Authorize(Roles = "Administrator,Pharmacist")]
    [ProducesResponseType<CancelSaleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CancelSaleResponse>> Cancel(
        int saleId,
        CancelSaleRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _sales.CancelAsync(saleId, request, cancellationToken));
    }
}
