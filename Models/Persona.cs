

namespace DGII.API.RNC.Models;

public class Persona
{
    public long Id { get; set; }                          // PK autoincremental
    public string Rnc { get; set; } = default!;           // RNC (único)
    public string RazonSocial { get; set; } = default!;   // Razón social
    public string? ActividadEconomica { get; set; }       // Actividad económica
    public DateTime? FechaInicioOperaciones { get; set; } // Fecha inicio
    public string Estado { get; set; } = "ACTIVO";        // ACTIVO / SUSPENDIDO
    public string? RegimenPago { get; set; }              // NORMAL / RST
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
