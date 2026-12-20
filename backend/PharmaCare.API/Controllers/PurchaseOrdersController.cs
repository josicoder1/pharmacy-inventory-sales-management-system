using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.PurchaseOrders;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/purchase-orders")]
[Authorize(Roles = "Administrator,Pharmacist")]
public sealed class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrderService _purchaseOrderService;

    public PurchaseOrdersController(IPurchaseOrderService purchaseOrderService)
    {
        _purchaseOrderService = purchaseOrderService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PurchaseOrderSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderSummaryDto>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] int? supplierId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var items = await _purchaseOrderService.GetAllAsync(status, supplierId, fromDate, toDate, cancellationToken);
        return Ok(items);
    }

    [HttpGet("receivable")]
    [ProducesResponseType<IReadOnlyList<PurchaseOrderDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderDetailDto>>> GetReceivable(CancellationToken cancellationToken)
    {
        var items = await _purchaseOrderService.GetReceivableAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("suggested-reorder")]
    [ProducesResponseType<IReadOnlyList<SuggestedReorderItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SuggestedReorderItemDto>>> GetSuggestedReorder(CancellationToken cancellationToken)
    {
        var items = await _purchaseOrderService.GetSuggestedReorderAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<PurchaseOrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseOrderDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _purchaseOrderService.GetByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType<PurchaseOrderDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseOrderDetailDto>> Create(
        [FromBody] CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _purchaseOrderService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.PurchaseOrderId }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<PurchaseOrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseOrderDetailDto>> Update(
        int id,
        [FromBody] UpdatePurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _purchaseOrderService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _purchaseOrderService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<PurchaseOrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseOrderDetailDto>> Approve(int id, CancellationToken cancellationToken)
    {
        var approved = await _purchaseOrderService.ApproveAsync(id, cancellationToken);
        return Ok(approved);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<PurchaseOrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseOrderDetailDto>> Cancel(
        int id,
        [FromBody] CancelPurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        var cancelled = await _purchaseOrderService.CancelAsync(id, request, cancellationToken);
        return Ok(cancelled);
    }
}
