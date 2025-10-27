// Controllers/MetricsController.cs
using DGII.API.RNC.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DGII.API.RNC.Controllers;

public record PersonasStatsDto(int Total, int Activos, int Suspendidos, int Rst);
public record SeriesDto(string[] Labels, int[] Values);

[ApiController]
[Route("api/metrics")]
public class MetricsController : ControllerBase
{
    private readonly AppDbContext _db;
    public MetricsController(AppDbContext db) => _db = db;

    // KPIs (ya te funciona, lo dejo de referencia)
    [HttpGet("summary")]
    public async Task<ActionResult<PersonasStatsDto>> Summary()
    {
        var total = await _db.Personas.CountAsync();
        var activos = await _db.Personas.CountAsync(p => p.Estado == "ACTIVO");
        var suspendidos = await _db.Personas.CountAsync(p => p.Estado == "SUSPENDIDO");
        var rst = await _db.Personas.CountAsync(p => p.RegimenPago == "RST");
        return new PersonasStatsDto(total, activos, suspendidos, rst);
    }

    // Últimos 6 meses usando FechaInicioOperaciones (usa UpdatedAt si prefieres)
    [HttpGet("monthly")]
    public async Task<ActionResult<SeriesDto>> Monthly()
    {
        var utcNow = DateTime.UtcNow;
        var start = new DateTime(utcNow.Year, utcNow.Month, 1).AddMonths(-5); // hace 6 meses (incluye el mes actual)

        var raw = await _db.Personas
            .Where(p => p.FechaInicioOperaciones != null && p.FechaInicioOperaciones >= start)
            .GroupBy(p => new { p.FechaInicioOperaciones!.Value.Year, p.FechaInicioOperaciones!.Value.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();

        // armamos 6 etiquetas consecutivas
        var labels = new List<string>();
        var values = new List<int>();
        var cursor = new DateTime(start.Year, start.Month, 1);
        for (int i = 0; i < 6; i++)
        {
            var y = cursor.Year;
            var m = cursor.Month;
            var count = raw.FirstOrDefault(r => r.Year == y && r.Month == m)?.Count ?? 0;
            labels.Add(cursor.ToString("MMM", System.Globalization.CultureInfo.GetCultureInfo("es-ES"))); // Ene, Feb...
            values.Add(count);
            cursor = cursor.AddMonths(1);
        }

        return new SeriesDto(labels.ToArray(), values.ToArray());
    }

    // Top 5 actividades económicas (más frecuentes)
    [HttpGet("top-actividades")]
    public async Task<ActionResult<SeriesDto>> TopActividades()
    {
        var data = await _db.Personas
            .Where(p => p.ActividadEconomica != null && p.ActividadEconomica != "")
            .GroupBy(p => p.ActividadEconomica!)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();

        var labels = data.Select(d => d.Name).ToArray();
        var values = data.Select(d => d.Count).ToArray();

        return new SeriesDto(labels, values);
    }
}
