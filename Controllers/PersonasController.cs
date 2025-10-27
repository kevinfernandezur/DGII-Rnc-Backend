using DGII.API.RNC.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DGII.API.RNC.Controllers;

[ApiController]
[Route("api/[controller]")] // /api/personas
public class PersonasController : ControllerBase
{
    private readonly AppDbContext _db;
    public PersonasController(AppDbContext db) => _db = db;

    /// <summary>
    /// Listado paginado O búsqueda por rnc vía querystring.
    /// - GET /api/personas                -> lista paginada
    /// - GET /api/personas?rnc=101000198 -> lista (0..N) por RNC
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? rnc = null,
                                         [FromQuery] int page = 1,
                                         [FromQuery] int pageSize = 50)
    {
        if (!string.IsNullOrWhiteSpace(rnc))
        {
            var key = rnc.Trim().ToUpperInvariant();
            var list = await _db.Personas
                .AsNoTracking()
                .Where(p => p.Rnc == key)
                .OrderBy(p => p.RazonSocial)
                .ToListAsync();

            return Ok(new { total = list.Count, page = 1, pageSize = list.Count, data = list });
        }

        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 500) pageSize = 50;

        var query = _db.Personas.AsNoTracking();
        var total = await query.CountAsync();

        var data = await query
            .OrderBy(p => p.RazonSocial)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { total, page, pageSize, data });
    }

    /// <summary>
    /// Búsqueda por RNC (ruta) cuando quieres una URL limpia: /api/personas/by-rnc/101000198
    /// Devuelve 0..N filas (permitiendo RNC duplicados).
    /// </summary>
    [HttpGet("by-rnc/{rnc}")]
    public async Task<IActionResult> GetByRnc(string rnc)
    {
        if (string.IsNullOrWhiteSpace(rnc)) return BadRequest("rnc requerido");
        var key = rnc.Trim().ToUpperInvariant();

        var list = await _db.Personas
            .AsNoTracking()
            .Where(p => p.Rnc == key)
            .OrderBy(p => p.RazonSocial)
            .ToListAsync();

        return Ok(new { total = list.Count, data = list });
    }

    /// <summary>
    /// Búsqueda textual con filtros y paginación:
    /// /api/personas/search?q=odont&estado=ACTIVO&regimen=RST&page=1&pageSize=20
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q = "",
                                            [FromQuery] string? estado = null,
                                            [FromQuery] string? regimen = null,
                                            [FromQuery] int page = 1,
                                            [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 500) pageSize = 20;

        // Import deja RNC, RazonSocial, Estado, RegimenPago en MAYÚSCULAS,
        // así evitamos ToUpper() en las columnas (mejor para índices).
        var term = (q ?? "").Trim().ToUpperInvariant();
        var est = string.IsNullOrWhiteSpace(estado) ? null : estado.Trim().ToUpperInvariant();
        var reg = string.IsNullOrWhiteSpace(regimen) ? null : regimen.Trim().ToUpperInvariant();

        var query = _db.Personas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(p =>
                p.Rnc.Contains(term) ||
                p.RazonSocial.Contains(term) ||
                (p.ActividadEconomica ?? string.Empty).ToUpper().Contains(term));
        }

        if (est is not null)
            query = query.Where(p => p.Estado == est);

        if (reg is not null)
            query = query.Where(p => p.RegimenPago == reg);

        var total = await query.CountAsync();

        var data = await query
            .OrderBy(p => p.RazonSocial)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { total, page, pageSize, data });
    }
}
