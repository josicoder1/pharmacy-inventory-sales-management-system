using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.Suppliers;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/suppliers")]
public sealed class SuppliersController : ControllerBase
{
    private readonly ISupplierService _suppliers;

    public SuppliersController(ISupplierService suppliers)
    {
        _suppliers = suppliers;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SupplierResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupplierResponse>>> GetAll(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        return Ok(await _suppliers.GetAllAsync(activeOnly, cancellationToken));
    }

    [HttpGet("{supplierId:int}")]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierResponse>> GetById(
        int supplierId,
        CancellationToken cancellationToken)
    {
        return Ok(await _suppliers.GetByIdAsync(supplierId, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SupplierResponse>> Create(
        [FromBody] SaveSupplierRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _suppliers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { supplierId = result.SupplierId }, result);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{supplierId:int}")]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierResponse>> Update(
        int supplierId,
        [FromBody] SaveSupplierRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _suppliers.UpdateAsync(supplierId, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPatch("{supplierId:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetStatus(
        int supplierId,
        [FromBody] UpdateSupplierStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _suppliers.SetActiveAsync(supplierId, request.IsActive, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{supplierId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        int supplierId,
        CancellationToken cancellationToken)
    {
        await _suppliers.DeleteAsync(supplierId, cancellationToken);
        return NoContent();
    }
}
