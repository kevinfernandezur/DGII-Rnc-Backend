using DGII.API.RNC.Models;
using Microsoft.EntityFrameworkCore;

namespace DGII.API.RNC.Infrastructure.Database;


public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Persona> Personas => Set<Persona>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Persona>(e =>
        {
            e.ToTable("Personas");

            e.HasKey(x => x.Id);

            // Índices para performance de búsqueda
            e.HasIndex(x => x.Rnc).IsUnique();
            e.HasIndex(x => x.RazonSocial);

            // Reglas de columnas
            e.Property(x => x.Rnc)
                .HasMaxLength(15)
                .IsRequired();

            e.Property(x => x.RazonSocial)
                .HasMaxLength(300)
                .IsRequired();

            e.Property(x => x.ActividadEconomica)
                .HasMaxLength(500);

            e.Property(x => x.Estado)
                .HasMaxLength(20)
                .HasDefaultValue("ACTIVO");

            e.Property(x => x.RegimenPago)
                .HasMaxLength(20);

            e.Property(x => x.UpdatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}
