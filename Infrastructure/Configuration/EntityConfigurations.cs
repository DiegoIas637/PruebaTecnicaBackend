using Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public sealed class MilkTypeConfiguration : IEntityTypeConfiguration<MilkTypeEntity>
{
    public void Configure(EntityTypeBuilder<MilkTypeEntity> e)
    {
        e.ToTable("MilkTypes", t =>
        {
            t.HasCheckConstraint("CK_MilkTypes_Density", "[DensityGramsPerLiter] > 0");
            t.HasCheckConstraint("CK_MilkTypes_Price", "[PriceCopPerLiter] >= 0 AND [ColdBonusCopPerLiter] >= 0");
        });
        e.HasKey(m => m.Code);
        e.Property(m => m.Code).HasMaxLength(20).IsUnicode(false);
        e.Property(m => m.ColdBonusMaxTemperatureC).HasPrecision(4, 1);
        e.Property(m => m.MaxAcceptedTemperatureC).HasPrecision(4, 1);
    }
}

public sealed class TankerTruckConfiguration : IEntityTypeConfiguration<TankerTruckEntity>
{
    public void Configure(EntityTypeBuilder<TankerTruckEntity> e)
    {
        e.ToTable("TankerTrucks", t => t.HasCheckConstraint("CK_TankerTrucks_Limits", "[CapacityLiters] > 0 AND [PayloadKg] > 0"));
        e.HasKey(t => t.Plate);
        e.Property(t => t.Plate).HasMaxLength(10).IsUnicode(false);
    }
}

public sealed class FarmTankConfiguration : IEntityTypeConfiguration<FarmTankEntity>
{
    public void Configure(EntityTypeBuilder<FarmTankEntity> e)
    {
        e.ToTable("FarmTanks");
        e.HasKey(t => t.Code);
        e.Property(t => t.Code).HasMaxLength(10).IsUnicode(false);
        e.Property(t => t.Route).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(t => t.Farm).HasMaxLength(120).IsRequired();
        e.Property(t => t.FarmerId).HasMaxLength(20).IsUnicode(false).IsRequired();
        e.HasIndex(t => t.Route).HasDatabaseName("IX_FarmTanks_Route");
        e.HasMany(t => t.CalibrationRows).WithOne().HasForeignKey(r => r.TankCode).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CalibrationRowConfiguration : IEntityTypeConfiguration<CalibrationRowEntity>
{
    public void Configure(EntityTypeBuilder<CalibrationRowEntity> e)
    {
        e.ToTable("CalibrationRows", t => t.HasCheckConstraint("CK_CalibrationRows_Values", "[HeightCm] > 0 AND [Liters] >= 0"));
        e.HasKey(r => new { r.TankCode, r.HeightCm });
        e.Property(r => r.TankCode).HasMaxLength(10).IsUnicode(false);
        e.Property(r => r.HeightCm).HasPrecision(5, 1);
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> e)
    {
        e.ToTable("Users", t => t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('RECOLECTOR', 'COORDINADOR_ACOPIO')"));
        e.HasKey(u => u.Id);
        e.Property(u => u.Username).HasMaxLength(50).IsUnicode(false).IsRequired();
        e.Property(u => u.PasswordHash).HasMaxLength(60).IsUnicode(false).IsFixedLength().IsRequired();
        e.Property(u => u.Role).HasMaxLength(30).IsUnicode(false).IsRequired();
        e.Property(u => u.Route).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(u => u.CreatedAt).HasPrecision(3);
        e.HasIndex(u => u.Username).IsUnique().HasDatabaseName("UX_Users_Username");
    }
}

public sealed class TripConfiguration : IEntityTypeConfiguration<TripEntity>
{
    public void Configure(EntityTypeBuilder<TripEntity> e)
    {
        e.ToTable("Trips", t =>
        {
            t.HasCheckConstraint("CK_Trips_LoadWithinLimits",
                "[LoadedLiters] >= 0 AND [LoadedGrams] >= 0 AND [LoadedLiters] <= [CapacityLiters] AND [LoadedGrams] <= [PayloadGrams]");
        });
        e.HasKey(t => t.Id);
        e.Property(t => t.Id).HasMaxLength(40).IsUnicode(false);
        e.Property(t => t.Route).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(t => t.Plate).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(t => t.MilkType).HasMaxLength(20).IsUnicode(false).IsRequired();
        e.HasIndex(t => t.Route).HasDatabaseName("IX_Trips_Route");
        e.HasOne<TankerTruckEntity>().WithMany().HasForeignKey(t => t.Plate).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<MilkTypeEntity>().WithMany().HasForeignKey(t => t.MilkType).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CollectionConfiguration : IEntityTypeConfiguration<CollectionEntity>
{
    public void Configure(EntityTypeBuilder<CollectionEntity> e)
    {
        e.ToTable("Collections", t =>
        {
            t.HasCheckConstraint("CK_Collections_Status", "[Status] IN ('Collected', 'NotCollected')");
            t.HasCheckConstraint("CK_Collections_Reason", "[Reason] IS NULL OR [Reason] IN ('MinimumHeight', 'Antibiotic', 'Temperature')");
            t.HasCheckConstraint("CK_Collections_Antibiotic", "[Antibiotic] IN ('Negative', 'Positive')");
            t.HasCheckConstraint("CK_Collections_Amounts", "[Liters] >= 0 AND [Grams] >= 0 AND [ValueCop] >= 0");
            t.HasCheckConstraint("CK_Collections_NotCollectedIsEmpty",
                "([Status] = 'Collected' AND [Reason] IS NULL) OR ([Status] = 'NotCollected' AND [Reason] IS NOT NULL AND [Liters] = 0 AND [ValueCop] = 0)");
        });
        e.HasKey(c => c.Id).IsClustered(false);
        e.Property(c => c.TripId).HasMaxLength(40).IsUnicode(false).IsRequired();
        e.Property(c => c.Tank).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(c => c.Farm).HasMaxLength(120).IsRequired();
        e.Property(c => c.MaskedFarmerId).HasMaxLength(20).IsUnicode(false).IsRequired();
        e.Property(c => c.Status).HasMaxLength(20).IsUnicode(false).IsRequired();
        e.Property(c => c.Reason).HasMaxLength(20).IsUnicode(false);
        e.Property(c => c.Antibiotic).HasMaxLength(10).IsUnicode(false).IsRequired();
        e.Property(c => c.HeightCm).HasPrecision(5, 1);
        e.Property(c => c.TemperatureC).HasPrecision(4, 1);
        e.Property(c => c.MeasurementEnd).HasPrecision(0);
        e.Property(c => c.RecordedAt).HasPrecision(0);
        e.Property(c => c.ReceivedAt).HasPrecision(3);

        e.HasIndex(c => new { c.TripId, c.RecordedAt, c.Id }).IsClustered().HasDatabaseName("CIX_Collections_Trip_RecordedAt");
        e.HasIndex(c => new { c.TripId, c.Status, c.RecordedAt, c.Id }).HasDatabaseName("IX_Collections_Trip_Status_RecordedAt");
        e.HasIndex(c => new { c.TripId, c.Tank, c.MeasurementEnd }).IsUnique().HasDatabaseName("UX_Collections_NaturalKey");
        e.HasOne<TripEntity>().WithMany().HasForeignKey(c => c.TripId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<FarmTankEntity>().WithMany().HasForeignKey(c => c.Tank).OnDelete(DeleteBehavior.Restrict);
    }
}
