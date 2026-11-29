using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FarmTanks",
                columns: table => new
                {
                    Code = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Route = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Farm = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FarmerId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmTanks", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "MilkTypes",
                columns: table => new
                {
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    DensityGramsPerLiter = table.Column<int>(type: "int", nullable: false),
                    PriceCopPerLiter = table.Column<int>(type: "int", nullable: false),
                    ColdBonusCopPerLiter = table.Column<int>(type: "int", nullable: false),
                    ColdBonusMaxTemperatureC = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    MaxAcceptedTemperatureC = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MilkTypes", x => x.Code);
                    table.CheckConstraint("CK_MilkTypes_Density", "[DensityGramsPerLiter] > 0");
                    table.CheckConstraint("CK_MilkTypes_Price", "[PriceCopPerLiter] >= 0 AND [ColdBonusCopPerLiter] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "TankerTrucks",
                columns: table => new
                {
                    Plate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CapacityLiters = table.Column<int>(type: "int", nullable: false),
                    PayloadKg = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TankerTrucks", x => x.Plate);
                    table.CheckConstraint("CK_TankerTrucks_Limits", "[CapacityLiters] > 0 AND [PayloadKg] > 0");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Username = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "char(60)", unicode: false, fixedLength: true, maxLength: 60, nullable: false),
                    Role = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Route = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.CheckConstraint("CK_Users_Role", "[Role] IN ('RECOLECTOR', 'COORDINADOR_ACOPIO')");
                });

            migrationBuilder.CreateTable(
                name: "CalibrationRows",
                columns: table => new
                {
                    TankCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    HeightCm = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    Liters = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalibrationRows", x => new { x.TankCode, x.HeightCm });
                    table.CheckConstraint("CK_CalibrationRows_Values", "[HeightCm] > 0 AND [Liters] >= 0");
                    table.ForeignKey(
                        name: "FK_CalibrationRows_FarmTanks_TankCode",
                        column: x => x.TankCode,
                        principalTable: "FarmTanks",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Trips",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Route = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Plate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MilkType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CapacityLiters = table.Column<int>(type: "int", nullable: false),
                    PayloadGrams = table.Column<long>(type: "bigint", nullable: false),
                    LoadedLiters = table.Column<long>(type: "bigint", nullable: false),
                    LoadedGrams = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trips", x => x.Id);
                    table.CheckConstraint("CK_Trips_LoadWithinLimits", "[LoadedLiters] >= 0 AND [LoadedGrams] >= 0 AND [LoadedLiters] <= [CapacityLiters] AND [LoadedGrams] <= [PayloadGrams]");
                    table.ForeignKey(
                        name: "FK_Trips_MilkTypes_MilkType",
                        column: x => x.MilkType,
                        principalTable: "MilkTypes",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Trips_TankerTrucks_Plate",
                        column: x => x.Plate,
                        principalTable: "TankerTrucks",
                        principalColumn: "Plate",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Collections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TripId = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Tank = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Farm = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MaskedFarmerId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    HeightCm = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    TemperatureC = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    Antibiotic = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Liters = table.Column<int>(type: "int", nullable: false),
                    Grams = table.Column<long>(type: "bigint", nullable: false),
                    ValueCop = table.Column<long>(type: "bigint", nullable: false),
                    MeasurementEnd = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Collections", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.CheckConstraint("CK_Collections_Amounts", "[Liters] >= 0 AND [Grams] >= 0 AND [ValueCop] >= 0");
                    table.CheckConstraint("CK_Collections_Antibiotic", "[Antibiotic] IN ('Negative', 'Positive')");
                    table.CheckConstraint("CK_Collections_NotCollectedIsEmpty", "([Status] = 'Collected' AND [Reason] IS NULL) OR ([Status] = 'NotCollected' AND [Reason] IS NOT NULL AND [Liters] = 0 AND [ValueCop] = 0)");
                    table.CheckConstraint("CK_Collections_Reason", "[Reason] IS NULL OR [Reason] IN ('MinimumHeight', 'Antibiotic', 'Temperature')");
                    table.CheckConstraint("CK_Collections_Status", "[Status] IN ('Collected', 'NotCollected')");
                    table.ForeignKey(
                        name: "FK_Collections_FarmTanks_Tank",
                        column: x => x.Tank,
                        principalTable: "FarmTanks",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Collections_Trips_TripId",
                        column: x => x.TripId,
                        principalTable: "Trips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "CIX_Collections_Trip_RecordedAt",
                table: "Collections",
                columns: new[] { "TripId", "RecordedAt", "Id" })
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Collections_Tank",
                table: "Collections",
                column: "Tank");

            migrationBuilder.CreateIndex(
                name: "IX_Collections_Trip_Status_RecordedAt",
                table: "Collections",
                columns: new[] { "TripId", "Status", "RecordedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_Collections_NaturalKey",
                table: "Collections",
                columns: new[] { "TripId", "Tank", "MeasurementEnd" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FarmTanks_Route",
                table: "FarmTanks",
                column: "Route");

            migrationBuilder.CreateIndex(
                name: "IX_Trips_MilkType",
                table: "Trips",
                column: "MilkType");

            migrationBuilder.CreateIndex(
                name: "IX_Trips_Plate",
                table: "Trips",
                column: "Plate");

            migrationBuilder.CreateIndex(
                name: "IX_Trips_Route",
                table: "Trips",
                column: "Route");

            migrationBuilder.CreateIndex(
                name: "UX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER [dbo].[TR_Collections_Immutable]
                ON [dbo].[Collections]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 51000, ''Collections are immutable: they cannot be modified or deleted.'', 1;
                END');
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_Collections_Immutable];");

            migrationBuilder.DropTable(
                name: "CalibrationRows");

            migrationBuilder.DropTable(
                name: "Collections");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "FarmTanks");

            migrationBuilder.DropTable(
                name: "Trips");

            migrationBuilder.DropTable(
                name: "MilkTypes");

            migrationBuilder.DropTable(
                name: "TankerTrucks");
        }
    }
}
