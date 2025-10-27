using CsvHelper.Configuration;

namespace DGII.API.RNC.Application.Import;

public sealed class DgiiRowMap : ClassMap<DgiiRow>
{
    public DgiiRowMap()
    {
        Map(m => m.Rnc).Name("RNC");

        Map(m => m.RazonSocial).Name("RAZÓN SOCIAL", "RAZON SOCIAL", "RAZON SOCIA", "RAZÓN SOCIA");
        Map(m => m.ActividadEconomica).Name("ACTIVIDAD ECONÓMICA", "ACTIVIDAD ECONOMICA", "ACTIVIDAD EC");
        Map(m => m.FechaInicioOperaciones).Name("FECHA DE INICIO OPERACIONES", "FECHA INICIO OPERACIONES", "FECHA DE INI");
        Map(m => m.Estado).Name("ESTADO");
        Map(m => m.RegimenDePago).Name("RÉGIMEN DE PAGO", "REGIMEN DE PAGO", "REGIMEN");
    }
}
