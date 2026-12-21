using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.Services;

namespace PharmaCare.API.Controllers;

public abstract class ExportControllerBase : ControllerBase
{
    protected IActionResult Respond<T>(T data, string? export, Func<T, ExportTable> buildTable, string baseName)
    {
        if (string.IsNullOrWhiteSpace(export)) return Ok(data);

        var format = export.Trim().ToLowerInvariant();
        if (format != "pdf" && format != "xlsx")
            return BadRequest(new { message = "export must be 'pdf' or 'xlsx'." });

        var file = ExportHelper.Create(buildTable(data), format, baseName);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
