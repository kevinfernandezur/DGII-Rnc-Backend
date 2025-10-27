namespace DGII.API.RNC.Application.Import;

// Debe calzar con los encabezados de tu archivo CSV/TXT
public class DgiiRow
{
    public string Rnc { get; set; } = "";
    public string RazonSocial { get; set; } = "";
    public string ActividadEconomica { get; set; } = "";
    public string FechaInicioOperaciones { get; set; } = ""; // la parseamos
    public string Estado { get; set; } = "";
    public string RegimenDePago { get; set; } = "";
}
