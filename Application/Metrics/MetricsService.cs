using DGII.API.RNC.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DGII.API.RNC.Application.Metrics;

public class MetricsService
{
    private readonly AppDbContext _db;
    public MetricsService(AppDbContext db) => _db = db;

    public async Task<DashboardMetricsDto> GetAsync(CancellationToken ct = default)
    {
        var dto = new DashboardMetricsDto();

        dto.Total = await _db.Personas.CountAsync(ct);
        dto.Activos = await _db.Personas.CountAsync(p => p.Estado == "ACTIVO", ct);
        dto.Suspendidos = await _db.Personas.CountAsync(p => p.Estado == "SUSPENDIDO", ct);

        dto.PorRegimen = await _db.Personas
            .GroupBy(p => p.RegimenPago ?? "SIN DATO")
            .Select(g => new { Regimen = g.Key, C = g.Count() })
            .OrderByDescending(x => x.C)
            .ToDictionaryAsync(x => x.Regimen, x => x.C, ct);

        dto.TopActividades = await _db.Personas
            .Where(p => p.ActividadEconomica != null && p.ActividadEconomica != "")
            .GroupBy(p => p.ActividadEconomica!)
            .Select(g => new { Act = g.Key, C = g.Count() })
            .OrderByDescending(x => x.C)
            .Take(10)
            .Select(x => new KeyValuePair<string, int>(x.Act, x.C))
            .ToListAsync(ct);

        return dto;
    }
}
