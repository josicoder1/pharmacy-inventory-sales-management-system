using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize(Roles = "Administrator,Pharmacist")]
public class StockMovementsController : ControllerBase
{
    private readonly IMovementHistoryService _service;
    public StockMovementsController(IMovementHistoryService service) => _service = service;

    [HttpGet("api/stock-movements/medicine/{medicineId:int}")]
    [HttpGet("api/medicines/{medicineId:int}/movements")]
    public async Task<IActionResult> GetByMedicine(int medicineId,
        [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken ct)
        => Ok(await _service.GetByMedicineAsync(medicineId, fromDate, toDate, ct));
}
