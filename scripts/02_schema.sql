USE [MilkCollectionDb];
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [FarmTanks] (
        [Code] varchar(10) NOT NULL,
        [Route] varchar(10) NOT NULL,
        [Farm] nvarchar(120) NOT NULL,
        [FarmerId] varchar(20) NOT NULL,
        CONSTRAINT [PK_FarmTanks] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [MilkTypes] (
        [Code] varchar(20) NOT NULL,
        [DensityGramsPerLiter] int NOT NULL,
        [PriceCopPerLiter] int NOT NULL,
        [ColdBonusCopPerLiter] int NOT NULL,
        [ColdBonusMaxTemperatureC] decimal(4,1) NOT NULL,
        [MaxAcceptedTemperatureC] decimal(4,1) NOT NULL,
        CONSTRAINT [PK_MilkTypes] PRIMARY KEY ([Code]),
        CONSTRAINT [CK_MilkTypes_Density] CHECK ([DensityGramsPerLiter] > 0),
        CONSTRAINT [CK_MilkTypes_Price] CHECK ([PriceCopPerLiter] >= 0 AND [ColdBonusCopPerLiter] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [TankerTrucks] (
        [Plate] varchar(10) NOT NULL,
        [CapacityLiters] int NOT NULL,
        [PayloadKg] int NOT NULL,
        CONSTRAINT [PK_TankerTrucks] PRIMARY KEY ([Plate]),
        CONSTRAINT [CK_TankerTrucks_Limits] CHECK ([CapacityLiters] > 0 AND [PayloadKg] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Username] varchar(50) NOT NULL,
        [PasswordHash] char(60) NOT NULL,
        [Role] varchar(30) NOT NULL,
        [Route] varchar(10) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset(3) NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('RECOLECTOR', 'COORDINADOR_ACOPIO'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [CalibrationRows] (
        [TankCode] varchar(10) NOT NULL,
        [HeightCm] decimal(5,1) NOT NULL,
        [Liters] int NOT NULL,
        CONSTRAINT [PK_CalibrationRows] PRIMARY KEY ([TankCode], [HeightCm]),
        CONSTRAINT [CK_CalibrationRows_Values] CHECK ([HeightCm] > 0 AND [Liters] >= 0),
        CONSTRAINT [FK_CalibrationRows_FarmTanks_TankCode] FOREIGN KEY ([TankCode]) REFERENCES [FarmTanks] ([Code]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [Trips] (
        [Id] varchar(40) NOT NULL,
        [Route] varchar(10) NOT NULL,
        [Plate] varchar(10) NOT NULL,
        [MilkType] varchar(20) NOT NULL,
        [CapacityLiters] int NOT NULL,
        [PayloadGrams] bigint NOT NULL,
        [LoadedLiters] bigint NOT NULL,
        [LoadedGrams] bigint NOT NULL,
        CONSTRAINT [PK_Trips] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Trips_LoadWithinLimits] CHECK ([LoadedLiters] >= 0 AND [LoadedGrams] >= 0 AND [LoadedLiters] <= [CapacityLiters] AND [LoadedGrams] <= [PayloadGrams]),
        CONSTRAINT [FK_Trips_MilkTypes_MilkType] FOREIGN KEY ([MilkType]) REFERENCES [MilkTypes] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Trips_TankerTrucks_Plate] FOREIGN KEY ([Plate]) REFERENCES [TankerTrucks] ([Plate]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE TABLE [Collections] (
        [Id] uniqueidentifier NOT NULL,
        [TripId] varchar(40) NOT NULL,
        [Tank] varchar(10) NOT NULL,
        [Farm] nvarchar(120) NOT NULL,
        [MaskedFarmerId] varchar(20) NOT NULL,
        [Status] varchar(20) NOT NULL,
        [Reason] varchar(20) NULL,
        [HeightCm] decimal(5,1) NOT NULL,
        [TemperatureC] decimal(4,1) NOT NULL,
        [Antibiotic] varchar(10) NOT NULL,
        [Liters] int NOT NULL,
        [Grams] bigint NOT NULL,
        [ValueCop] bigint NOT NULL,
        [MeasurementEnd] datetimeoffset(0) NOT NULL,
        [RecordedAt] datetimeoffset(0) NOT NULL,
        [ReceivedAt] datetimeoffset(3) NOT NULL,
        CONSTRAINT [PK_Collections] PRIMARY KEY NONCLUSTERED ([Id]),
        CONSTRAINT [CK_Collections_Amounts] CHECK ([Liters] >= 0 AND [Grams] >= 0 AND [ValueCop] >= 0),
        CONSTRAINT [CK_Collections_Antibiotic] CHECK ([Antibiotic] IN ('Negative', 'Positive')),
        CONSTRAINT [CK_Collections_NotCollectedIsEmpty] CHECK (([Status] = 'Collected' AND [Reason] IS NULL) OR ([Status] = 'NotCollected' AND [Reason] IS NOT NULL AND [Liters] = 0 AND [ValueCop] = 0)),
        CONSTRAINT [CK_Collections_Reason] CHECK ([Reason] IS NULL OR [Reason] IN ('MinimumHeight', 'Antibiotic', 'Temperature')),
        CONSTRAINT [CK_Collections_Status] CHECK ([Status] IN ('Collected', 'NotCollected')),
        CONSTRAINT [FK_Collections_FarmTanks_Tank] FOREIGN KEY ([Tank]) REFERENCES [FarmTanks] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Collections_Trips_TripId] FOREIGN KEY ([TripId]) REFERENCES [Trips] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE CLUSTERED INDEX [CIX_Collections_Trip_RecordedAt] ON [Collections] ([TripId], [RecordedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Collections_Tank] ON [Collections] ([Tank]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Collections_Trip_Status_RecordedAt] ON [Collections] ([TripId], [Status], [RecordedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Collections_NaturalKey] ON [Collections] ([TripId], [Tank], [MeasurementEnd]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FarmTanks_Route] ON [FarmTanks] ([Route]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Trips_MilkType] ON [Trips] ([MilkType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Trips_Plate] ON [Trips] ([Plate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Trips_Route] ON [Trips] ([Route]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    EXEC(N'CREATE TRIGGER [dbo].[TR_Collections_Immutable]
    ON [dbo].[Collections]
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51000, ''Collections are immutable: they cannot be modified or deleted.'', 1;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129003909_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129003909_InitialCreate', N'10.0.15');
END;

COMMIT;
GO
