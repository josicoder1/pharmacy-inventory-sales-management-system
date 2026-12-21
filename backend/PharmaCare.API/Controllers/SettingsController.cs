using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.Settings;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public sealed class SettingsController : ControllerBase
{
    private readonly ISystemSettingsService _settings;

    public SettingsController(ISystemSettingsService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    [ProducesResponseType<SystemSettingsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SystemSettingsResponse>> Get(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetAsync(cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut]
    [ProducesResponseType<SystemSettingsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SystemSettingsResponse>> Update(
        [FromBody] UpdateSystemSettingsRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _settings.UpdateAsync(request, cancellationToken));
    }
}
