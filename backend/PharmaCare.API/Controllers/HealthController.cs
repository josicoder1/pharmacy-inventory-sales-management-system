using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;

namespace PharmaCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly PharmacyDbContext _db;

    public HealthController(PharmacyDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
        return Ok(new
        {
            service = "PharmaCare.API",
            databaseConnected = canConnect,
            timestampUtc = DateTime.UtcNow
        });
    }
}
