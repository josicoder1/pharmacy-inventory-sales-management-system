using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.Returns;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize(Roles = "Administrator,Pharmacist")]
[Route("api/returns")]
public sealed class ReturnsController(IReturnService returns) : ControllerBase
{
    private readonly IReturnService _returns = returns;

    [HttpGet("/api/sales/by-receipt/{receiptNumber}/returnable")]
    [ProducesResponseType<ReturnableSaleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReturnableSaleResponse>> GetReturnableByReceipt(
        string receiptNumber,
        CancellationToken cancellationToken)
    {
        return Ok(await _returns.GetReturnableByReceiptAsync(receiptNumber, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ReturnResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnResponse>> Create(
        CreateReturnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _returns.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
