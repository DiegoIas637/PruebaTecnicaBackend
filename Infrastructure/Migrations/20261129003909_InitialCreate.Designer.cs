using System;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261129003909_InitialCreate")]
    partial class InitialCreate
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("Infrastructure.Entities.CalibrationRowEntity", b =>
                {
                    b.Property<string>("TankCode")
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<decimal>("HeightCm")
                        .HasPrecision(5, 1)
                        .HasColumnType("decimal(5,1)");

                    b.Property<int>("Liters")
                        .HasColumnType("int");

                    b.HasKey("TankCode", "HeightCm");

                    b.ToTable("CalibrationRows", null, t =>
                        {
                            t.HasCheckConstraint("CK_CalibrationRows_Values", "[HeightCm] > 0 AND [Liters] >= 0");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.CollectionEntity", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Antibiotic")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<string>("Farm")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("nvarchar(120)");

                    b.Property<long>("Grams")
                        .HasColumnType("bigint");

                    b.Property<decimal>("HeightCm")
                        .HasPrecision(5, 1)
                        .HasColumnType("decimal(5,1)");

                    b.Property<int>("Liters")
                        .HasColumnType("int");

                    b.Property<string>("MaskedFarmerId")
                        .IsRequired()
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<DateTimeOffset>("MeasurementEnd")
                        .HasPrecision(0)
                        .HasColumnType("datetimeoffset(0)");

                    b.Property<string>("Reason")
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<DateTimeOffset>("ReceivedAt")
                        .HasPrecision(3)
                        .HasColumnType("datetimeoffset(3)");

                    b.Property<DateTimeOffset>("RecordedAt")
                        .HasPrecision(0)
                        .HasColumnType("datetimeoffset(0)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<string>("Tank")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<decimal>("TemperatureC")
                        .HasPrecision(4, 1)
                        .HasColumnType("decimal(4,1)");

                    b.Property<string>("TripId")
                        .IsRequired()
                        .HasMaxLength(40)
                        .IsUnicode(false)
                        .HasColumnType("varchar(40)");

                    b.Property<long>("ValueCop")
                        .HasColumnType("bigint");

                    b.HasKey("Id");

                    SqlServerKeyBuilderExtensions.IsClustered(b.HasKey("Id"), false);

                    b.HasIndex("Tank");

                    b.HasIndex("TripId", "RecordedAt", "Id")
                        .HasDatabaseName("CIX_Collections_Trip_RecordedAt");

                    SqlServerIndexBuilderExtensions.IsClustered(b.HasIndex("TripId", "RecordedAt", "Id"));

                    b.HasIndex("TripId", "Tank", "MeasurementEnd")
                        .IsUnique()
                        .HasDatabaseName("UX_Collections_NaturalKey");

                    b.HasIndex("TripId", "Status", "RecordedAt", "Id")
                        .HasDatabaseName("IX_Collections_Trip_Status_RecordedAt");

                    b.ToTable("Collections", null, t =>
                        {
                            t.HasCheckConstraint("CK_Collections_Amounts", "[Liters] >= 0 AND [Grams] >= 0 AND [ValueCop] >= 0");

                            t.HasCheckConstraint("CK_Collections_Antibiotic", "[Antibiotic] IN ('Negative', 'Positive')");

                            t.HasCheckConstraint("CK_Collections_NotCollectedIsEmpty", "([Status] = 'Collected' AND [Reason] IS NULL) OR ([Status] = 'NotCollected' AND [Reason] IS NOT NULL AND [Liters] = 0 AND [ValueCop] = 0)");

                            t.HasCheckConstraint("CK_Collections_Reason", "[Reason] IS NULL OR [Reason] IN ('MinimumHeight', 'Antibiotic', 'Temperature')");

                            t.HasCheckConstraint("CK_Collections_Status", "[Status] IN ('Collected', 'NotCollected')");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.FarmTankEntity", b =>
                {
                    b.Property<string>("Code")
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<string>("Farm")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("nvarchar(120)");

                    b.Property<string>("FarmerId")
                        .IsRequired()
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<string>("Route")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.HasKey("Code");

                    b.HasIndex("Route")
                        .HasDatabaseName("IX_FarmTanks_Route");

                    b.ToTable("FarmTanks", (string)null);
                });

            modelBuilder.Entity("Infrastructure.Entities.MilkTypeEntity", b =>
                {
                    b.Property<string>("Code")
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<int>("ColdBonusCopPerLiter")
                        .HasColumnType("int");

                    b.Property<decimal>("ColdBonusMaxTemperatureC")
                        .HasPrecision(4, 1)
                        .HasColumnType("decimal(4,1)");

                    b.Property<int>("DensityGramsPerLiter")
                        .HasColumnType("int");

                    b.Property<decimal>("MaxAcceptedTemperatureC")
                        .HasPrecision(4, 1)
                        .HasColumnType("decimal(4,1)");

                    b.Property<int>("PriceCopPerLiter")
                        .HasColumnType("int");

                    b.HasKey("Code");

                    b.ToTable("MilkTypes", null, t =>
                        {
                            t.HasCheckConstraint("CK_MilkTypes_Density", "[DensityGramsPerLiter] > 0");

                            t.HasCheckConstraint("CK_MilkTypes_Price", "[PriceCopPerLiter] >= 0 AND [ColdBonusCopPerLiter] >= 0");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.TankerTruckEntity", b =>
                {
                    b.Property<string>("Plate")
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<int>("CapacityLiters")
                        .HasColumnType("int");

                    b.Property<int>("PayloadKg")
                        .HasColumnType("int");

                    b.HasKey("Plate");

                    b.ToTable("TankerTrucks", null, t =>
                        {
                            t.HasCheckConstraint("CK_TankerTrucks_Limits", "[CapacityLiters] > 0 AND [PayloadKg] > 0");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.TripEntity", b =>
                {
                    b.Property<string>("Id")
                        .HasMaxLength(40)
                        .IsUnicode(false)
                        .HasColumnType("varchar(40)");

                    b.Property<int>("CapacityLiters")
                        .HasColumnType("int");

                    b.Property<long>("LoadedGrams")
                        .HasColumnType("bigint");

                    b.Property<long>("LoadedLiters")
                        .HasColumnType("bigint");

                    b.Property<string>("MilkType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .IsUnicode(false)
                        .HasColumnType("varchar(20)");

                    b.Property<long>("PayloadGrams")
                        .HasColumnType("bigint");

                    b.Property<string>("Plate")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<string>("Route")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.HasKey("Id");

                    b.HasIndex("MilkType");

                    b.HasIndex("Plate");

                    b.HasIndex("Route")
                        .HasDatabaseName("IX_Trips_Route");

                    b.ToTable("Trips", null, t =>
                        {
                            t.HasCheckConstraint("CK_Trips_LoadWithinLimits", "[LoadedLiters] >= 0 AND [LoadedGrams] >= 0 AND [LoadedLiters] <= [CapacityLiters] AND [LoadedGrams] <= [PayloadGrams]");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.UserEntity", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasPrecision(3)
                        .HasColumnType("datetimeoffset(3)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("bit");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasMaxLength(60)
                        .IsUnicode(false)
                        .HasColumnType("char(60)")
                        .IsFixedLength();

                    b.Property<string>("Role")
                        .IsRequired()
                        .HasMaxLength(30)
                        .IsUnicode(false)
                        .HasColumnType("varchar(30)");

                    b.Property<string>("Route")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<string>("Username")
                        .IsRequired()
                        .HasMaxLength(50)
                        .IsUnicode(false)
                        .HasColumnType("varchar(50)");

                    b.HasKey("Id");

                    b.HasIndex("Username")
                        .IsUnique()
                        .HasDatabaseName("UX_Users_Username");

                    b.ToTable("Users", null, t =>
                        {
                            t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('RECOLECTOR', 'COORDINADOR_ACOPIO')");
                        });
                });

            modelBuilder.Entity("Infrastructure.Entities.CalibrationRowEntity", b =>
                {
                    b.HasOne("Infrastructure.Entities.FarmTankEntity", null)
                        .WithMany("CalibrationRows")
                        .HasForeignKey("TankCode")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("Infrastructure.Entities.CollectionEntity", b =>
                {
                    b.HasOne("Infrastructure.Entities.FarmTankEntity", null)
                        .WithMany()
                        .HasForeignKey("Tank")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("Infrastructure.Entities.TripEntity", null)
                        .WithMany()
                        .HasForeignKey("TripId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("Infrastructure.Entities.TripEntity", b =>
                {
                    b.HasOne("Infrastructure.Entities.MilkTypeEntity", null)
                        .WithMany()
                        .HasForeignKey("MilkType")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("Infrastructure.Entities.TankerTruckEntity", null)
                        .WithMany()
                        .HasForeignKey("Plate")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("Infrastructure.Entities.FarmTankEntity", b =>
                {
                    b.Navigation("CalibrationRows");
                });
#pragma warning restore 612, 618
        }
    }
}
