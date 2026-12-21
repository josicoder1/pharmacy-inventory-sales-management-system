using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.StockControl;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/stocktakes")]
[Authorize(Roles = "Administrator,Pharmacist")]
public class StocktakesController : ControllerBase
{
    private readonly IStocktakeService _service;
    public StocktakesController(IStocktakeService service) => _service = service;

    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var result = await _service.CreateAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = result.StocktakeId }, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await _service.GetAllAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct) => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPut("{id:int}/counts")]
    public async Task<IActionResult> SaveCounts(int id, [FromBody] SaveStocktakeCountsRequest request, CancellationToken ct)
        => Ok(await _service.SaveCountsAsync(id, request, ct));

    [HttpPost("{id:int}/post")]
    public async Task<IActionResult> Post(int id, CancellationToken ct) => Ok(await _service.PostAsync(id, ct));
}
