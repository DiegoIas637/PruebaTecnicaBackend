using Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Context;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MilkTypeEntity> MilkTypes => Set<MilkTypeEntity>();
    public DbSet<TankerTruckEntity> TankerTrucks => Set<TankerTruckEntity>();
    public DbSet<FarmTankEntity> FarmTanks => Set<FarmTankEntity>();
    public DbSet<CalibrationRowEntity> CalibrationRows => Set<CalibrationRowEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<TripEntity> Trips => Set<TripEntity>();
    public DbSet<CollectionEntity> Collections => Set<CollectionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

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
        if (ChangeTracker.Entries<CollectionEntity>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Collections are immutable: they cannot be modified or deleted.");
    }
}
