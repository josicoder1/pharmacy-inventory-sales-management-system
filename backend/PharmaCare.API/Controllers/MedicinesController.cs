using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/medicines")]
public sealed class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicines;
    private readonly ICurrentUserService _currentUser;

    public MedicinesController(IMedicineService medicines, ICurrentUserService currentUser)
    {
        _medicines = medicines;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MedicineResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MedicineResponse>>> Get(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        return Ok(await _medicines.GetAsync(search, cancellationToken));
    }

    [HttpGet("{medicineId:int}")]
    [ProducesResponseType<MedicineResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MedicineResponse>> GetById(int medicineId, CancellationToken cancellationToken)
    {
        return Ok(await _medicines.GetByIdAsync(medicineId, cancellationToken));
    }

    [HttpGet("{medicineId:int}/availability")]
    [ProducesResponseType<MedicineAvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MedicineAvailabilityResponse>> GetAvailability(
        int medicineId,
        CancellationToken cancellationToken)
    {
        var includeBatches = _currentUser.RoleName is "Administrator" or "Pharmacist";
        return Ok(await _medicines.GetAvailabilityAsync(medicineId, includeBatches, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Pharmacist")]
    [HttpPost]
    [ProducesResponseType<MedicineResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MedicineResponse>> Create(
        SaveMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _medicines.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { medicineId = result.MedicineId }, result);
    }

    [Authorize(Roles = "Administrator,Pharmacist")]
    [HttpPut("{medicineId:int}")]
    [ProducesResponseType<MedicineResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MedicineResponse>> Update(
        int medicineId,
        SaveMedicineRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _medicines.UpdateAsync(medicineId, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Pharmacist")]
    [HttpPatch("{medicineId:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetActive(
        int medicineId,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        await _medicines.SetActiveAsync(medicineId, request.IsActive, cancellationToken);
        return NoContent();
    }
}
