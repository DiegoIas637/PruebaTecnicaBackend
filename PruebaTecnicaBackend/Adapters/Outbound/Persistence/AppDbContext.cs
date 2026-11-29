using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Outbound.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<MilkCollection> Collections => Set<MilkCollection>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        var instant = new ValueConverter<DateTimeOffset, long>(
            v => v.ToUnixTimeMilliseconds(), v => DateTimeOffset.FromUnixTimeMilliseconds(v));

        mb.Entity<Trip>(e =>
        {
            e.ToTable("trips");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasMaxLength(40);
            e.Property(t => t.Route).HasMaxLength(10).IsRequired();
            e.Property(t => t.Plate).HasMaxLength(10).IsRequired();
            e.Property(t => t.MilkType).HasMaxLength(20).IsRequired();
        });

        mb.Entity<MilkCollection>(e =>
        {
            e.ToTable("collections");
            e.HasKey(c => c.Id);
            e.Property(c => c.TripId).HasMaxLength(40).IsRequired();
            e.Property(c => c.Tank).HasMaxLength(10).IsRequired();
            e.Property(c => c.Farm).HasMaxLength(120).IsRequired();
            e.Property(c => c.MaskedFarmerId).HasMaxLength(20).IsRequired();
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Reason).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Antibiotic).HasConversion<string>().HasMaxLength(10);
            e.Property(c => c.HeightCm).HasPrecision(5, 1);
            e.Property(c => c.TemperatureC).HasPrecision(4, 1);
            e.Property(c => c.MeasurementEnd).HasConversion(instant);
            e.Property(c => c.RecordedAt).HasConversion(instant);
            e.Property(c => c.ReceivedAt).HasConversion(instant);

            e.HasIndex(c => new { c.TripId, c.RecordedAt, c.Id }).HasDatabaseName("ix_collections_trip_recorded");
            e.HasIndex(c => new { c.TripId, c.Status, c.RecordedAt, c.Id }).HasDatabaseName("ix_collections_trip_status_recorded");
            e.HasIndex(c => new { c.TripId, c.Tank, c.MeasurementEnd }).IsUnique().HasDatabaseName("ux_collections_natural_key");
            e.HasOne<Trip>().WithMany().HasForeignKey(c => c.TripId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RejectCollectionChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RejectCollectionChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RejectCollectionChanges()
    {
        if (ChangeTracker.Entries<MilkCollection>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Collections are immutable: they cannot be modified or deleted.");
    }
}
