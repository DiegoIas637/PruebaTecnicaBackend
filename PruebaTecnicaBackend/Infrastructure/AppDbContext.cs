using Microsoft.EntityFrameworkCore;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Viaje> Viajes => Set<Viaje>();
    public DbSet<Recoleccion> Recolecciones => Set<Recoleccion>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Instantes como milisegundos UTC (long): ordenables e indexables en cualquier motor.
        var instante = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTimeOffset, long>(
            v => v.ToUnixTimeMilliseconds(), v => DateTimeOffset.FromUnixTimeMilliseconds(v));

        mb.Entity<Viaje>(e =>
        {
            e.ToTable("viajes");
            e.HasKey(v => v.Id);
            e.Property(v => v.Id).HasMaxLength(40);
            e.Property(v => v.Ruta).HasMaxLength(10).IsRequired();
            e.Property(v => v.Placa).HasMaxLength(10).IsRequired();
            e.Property(v => v.TipoLeche).HasMaxLength(20).IsRequired();
        });

        mb.Entity<Recoleccion>(e =>
        {
            e.ToTable("recolecciones");
            e.HasKey(r => r.Id);
            e.Property(r => r.ViajeId).HasMaxLength(40).IsRequired();
            e.Property(r => r.Tanque).HasMaxLength(10).IsRequired();
            e.Property(r => r.Finca).HasMaxLength(120).IsRequired();
            e.Property(r => r.CedulaEnmascarada).HasMaxLength(20).IsRequired();
            e.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Motivo).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Antibiotico).HasConversion<string>().HasMaxLength(10);
            e.Property(r => r.AlturaCm).HasPrecision(5, 1);
            e.Property(r => r.TemperaturaC).HasPrecision(4, 1);
            e.Property(r => r.MedicionFin).HasConversion(instante);
            e.Property(r => r.RegistradaEn).HasConversion(instante);
            e.Property(r => r.RecibidaEn).HasConversion(instante);

            // Listado paginado por viaje (con y sin filtro de estado) sin recorrer las 40.000+ filas del historial.
            e.HasIndex(r => new { r.ViajeId, r.RegistradaEn, r.Id }).HasDatabaseName("ix_recolecciones_viaje_fecha");
            e.HasIndex(r => new { r.ViajeId, r.Estado, r.RegistradaEn, r.Id }).HasDatabaseName("ix_recolecciones_viaje_estado_fecha");
            // Clave natural: un reintento de la tablet no duplica la recolección.
            e.HasIndex(r => new { r.ViajeId, r.Tanque, r.MedicionFin }).IsUnique().HasDatabaseName("ux_recolecciones_clave");
            e.HasOne<Viaje>().WithMany().HasForeignKey(r => r.ViajeId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    // Una recolección no se modifica ni se elimina: se rechaza también por la vía de EF (los triggers cubren el SQL directo).
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RechazarCambiosEnRecolecciones();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RechazarCambiosEnRecolecciones();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RechazarCambiosEnRecolecciones()
    {
        if (ChangeTracker.Entries<Recoleccion>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Las recolecciones son inmutables: no se modifican ni se eliminan.");
    }
}
