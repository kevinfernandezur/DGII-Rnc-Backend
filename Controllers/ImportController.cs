using DGII.API.RNC.Application.Import;
using Microsoft.AspNetCore.Mvc;

namespace DGII.API.RNC.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImportController : ControllerBase
{
    private readonly ImportService _import;
    public ImportController(ImportService import) => _import = import;

    [HttpPost("csv")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(200_000_000)] // ~200 MB
    public async Task<IActionResult> UploadCsv(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest("Archivo vacío");
        using var stream = file.OpenReadStream();
        var n = await _import.ImportFromStreamAsync(stream, ct);
        return Ok(new { imported = n });
    }
}
