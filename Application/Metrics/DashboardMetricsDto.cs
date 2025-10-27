namespace DGII.API.RNC.Application.Metrics;

public class DashboardMetricsDto
{
    public int Total { get; set; }
    public int Activos { get; set; }
    public int Suspendidos { get; set; }

    public Dictionary<string, int> PorRegimen { get; set; } = new();
    public List<KeyValuePair<string, int>> TopActividades { get; set; } = new();
}
