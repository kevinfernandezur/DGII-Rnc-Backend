using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using DGII.API.RNC.Infrastructure.Database;
using DGII.API.RNC.Models;
using Microsoft.EntityFrameworkCore;

namespace DGII.API.RNC.Application.Import;

public class ImportService
{
    private readonly AppDbContext _db;
    public ImportService(AppDbContext db) => _db = db;

    public async Task<int> ImportFromStreamAsync(Stream fileStream, CancellationToken ct = default)
    {
        // === Config CSV robusta: encabezados con/sin acentos, separador auto ===
        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            DetectDelimiter = true,
            TrimOptions = TrimOptions.Trim,
            IgnoreBlankLines = true,
            BadDataFound = null,
            MissingFieldFound = null,
            HeaderValidated = null,
            PrepareHeaderForMatch = args => RemoveDiacritics(args.Header).ToUpperInvariant().Trim()
        };

        // Lee el archivo en UTF-8 (guarda el CSV como UTF-8)
        using var reader = new StreamReader(
            fileStream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1 << 16,
            leaveOpen: false
        );

        using var csv = new CsvReader(reader, csvConfig);
        csv.Context.RegisterClassMap<DgiiRowMap>(); // acepta encabezados con/sin acentos
        var rows = csv.GetRecords<DgiiRow>();

        // Conexión SQL
        var connStr = _db.Database.GetDbConnection().ConnectionString;
        using var sqlConn = new SqlConnection(connStr);
        await sqlConn.OpenAsync(ct);

        // Crea STAGING si no existe + índice único compuesto (ignora duplicados exactos) + limpieza
        var ensureStagingSql = @"
IF OBJECT_ID('dbo.Personas_Staging') IS NULL
BEGIN
  CREATE TABLE dbo.Personas_Staging(
    Rnc                    nvarchar(15)   NOT NULL,
    RazonSocial            nvarchar(300)  NOT NULL,
    ActividadEconomica     nvarchar(500)  NULL,
    FechaInicioOperaciones date           NULL,
    Estado                 nvarchar(20)   NOT NULL,
    RegimenPago            nvarchar(20)   NULL
  );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes 
               WHERE name = 'UX_Personas_Staging_Rnc_Razon' 
                 AND object_id = OBJECT_ID('dbo.Personas_Staging'))
BEGIN
  CREATE UNIQUE INDEX UX_Personas_Staging_Rnc_Razon
  ON dbo.Personas_Staging (Rnc, RazonSocial)
  WITH (IGNORE_DUP_KEY = ON);
END;

TRUNCATE TABLE dbo.Personas_Staging;";
        using (var cmd = new SqlCommand(ensureStagingSql, sqlConn))
            await cmd.ExecuteNonQueryAsync(ct);

        // === Carga masiva por lotes a STAGING ===
        var table = BuildDataTable();
        int total = 0;
        const int BATCH = 100_000;

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.Rnc)) continue;

            var row = table.NewRow();
            row["Rnc"] = Clean(r.Rnc);
            row["RazonSocial"] = Clean(r.RazonSocial);
            row["ActividadEconomica"] = string.IsNullOrWhiteSpace(r.ActividadEconomica) ? DBNull.Value : r.ActividadEconomica.Trim();
            row["FechaInicioOperaciones"] = ParseDateOrDbNull(r.FechaInicioOperaciones);
            row["Estado"] = NormalizeEstado(r.Estado);
            row["RegimenPago"] = NormalizeRegimen(r.RegimenDePago) ?? (object)DBNull.Value;

            table.Rows.Add(row);
            total++;

            if (table.Rows.Count >= BATCH)
            {
                await BulkWriteAsync(sqlConn, table, "dbo.Personas_Staging", ct);
                table.Clear();
            }
        }

        if (table.Rows.Count > 0)
        {
            await BulkWriteAsync(sqlConn, table, "dbo.Personas_Staging", ct);
            table.Clear();
        }

        // === MERGE por clave compuesta (Rnc, RazonSocial) ===
        var mergeSql = @"
WITH S AS (
  SELECT
    Rnc,
    RazonSocial,
    MAX(ActividadEconomica)     AS ActividadEconomica,
    MAX(FechaInicioOperaciones) AS FechaInicioOperaciones,
    MAX(Estado)                 AS Estado,
    MAX(RegimenPago)            AS RegimenPago
  FROM dbo.Personas_Staging
  GROUP BY Rnc, RazonSocial
)
MERGE dbo.Personas AS T
USING S
  ON T.Rnc = S.Rnc AND T.RazonSocial = S.RazonSocial
WHEN MATCHED THEN UPDATE SET
  T.ActividadEconomica = S.ActividadEconomica,
  T.FechaInicioOperaciones = S.FechaInicioOperaciones,
  T.Estado = S.Estado,
  T.RegimenPago = S.RegimenPago,
  T.UpdatedAt = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET THEN
  INSERT (Rnc, RazonSocial, ActividadEconomica, FechaInicioOperaciones, Estado, RegimenPago)
  VALUES (S.Rnc, S.RazonSocial, S.ActividadEconomica, S.FechaInicioOperaciones, S.Estado, S.RegimenPago);";
        using (var cmd = new SqlCommand(mergeSql, sqlConn))
            await cmd.ExecuteNonQueryAsync(ct);

        // Limpia STAGING
        using (var cmd = new SqlCommand("TRUNCATE TABLE dbo.Personas_Staging;", sqlConn))
            await cmd.ExecuteNonQueryAsync(ct);

        return total;
    }

    // ===== helpers =====
    private static DataTable BuildDataTable()
    {
        var dt = new DataTable();
        dt.Columns.Add("Rnc", typeof(string));
        dt.Columns.Add("RazonSocial", typeof(string));
        dt.Columns.Add("ActividadEconomica", typeof(string));
        dt.Columns.Add("FechaInicioOperaciones", typeof(DateTime));
        dt.Columns.Add("Estado", typeof(string));
        dt.Columns.Add("RegimenPago", typeof(string));
        return dt;
    }

    private static async Task BulkWriteAsync(SqlConnection conn, DataTable table, string destination, CancellationToken ct)
    {
        using var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.TableLock, null)
        {
            DestinationTableName = destination,
            BatchSize = table.Rows.Count,
            BulkCopyTimeout = 0 // sin límite
        };
        bulk.ColumnMappings.Add("Rnc", "Rnc");
        bulk.ColumnMappings.Add("RazonSocial", "RazonSocial");
        bulk.ColumnMappings.Add("ActividadEconomica", "ActividadEconomica");
        bulk.ColumnMappings.Add("FechaInicioOperaciones", "FechaInicioOperaciones");
        bulk.ColumnMappings.Add("Estado", "Estado");
        bulk.ColumnMappings.Add("RegimenPago", "RegimenPago");

        await bulk.WriteToServerAsync(table, ct);
    }

    private static string Clean(string s) => RemoveDiacritics(s).Trim().ToUpperInvariant();

    private static string NormalizeEstado(string s)
    {
        s = (s ?? "").Trim().ToUpperInvariant();
        return s.Contains("SUSP") ? "SUSPENDIDO" : "ACTIVO";
    }

    private static string? NormalizeRegimen(string s)
    {
        s = (s ?? "").Trim().ToUpperInvariant();
        if (s.Contains("RST")) return "RST";
        if (s.Contains("NORMAL")) return "NORMAL";
        return string.IsNullOrEmpty(s) ? null : s;
    }

    private static object ParseDateOrDbNull(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return DBNull.Value;
        var formats = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "dd-MM-yyyy", "MM/dd/yyyy" };
        if (DateTime.TryParseExact(s.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.Date;
        if (DateTime.TryParse(s, out dt)) return dt.Date;
        return DBNull.Value;
    }

    private static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(c);
            if (uc != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
