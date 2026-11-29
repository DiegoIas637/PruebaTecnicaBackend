USE [MilkCollectionDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM [dbo].[Trips] WHERE [Id] = 'V-R07-1119')
BEGIN
    BEGIN TRANSACTION;

    DECLARE @Collections TABLE (
        [Id] uniqueidentifier,
        [Tank] varchar(10),
        [HeightCm] decimal(5,1),
        [Liters] int,
        [TemperatureC] decimal(4,1),
        [RecordedAt] datetimeoffset(0)
    );

    INSERT INTO @Collections ([Id], [Tank], [HeightCm], [Liters], [TemperatureC], [RecordedAt]) VALUES
        ('0e7c1a00-0101-4b1d-8c00-000000000101', 'T-0101', 75.4, 1180, 3.6, '2026-11-19T05:12:00-05:00'),
        ('0e7c1a00-0105-4b1d-8c00-000000000105', 'T-0105', 69.2, 1060, 3.9, '2026-11-19T05:34:00-05:00'),
        ('0e7c1a00-0118-4b1d-8c00-000000000118', 'T-0118', 78.6, 1240, 4.3, '2026-11-19T05:58:00-05:00'),
        ('0e7c1a00-0122-4b1d-8c00-000000000122', 'T-0122', 72.3, 1120, 3.7, '2026-11-19T06:21:00-05:00'),
        ('0e7c1a00-0130-4b1d-8c00-000000000130', 'T-0130', 71.3, 1100, 4.1, '2026-11-19T06:44:00-05:00');

    DECLARE @Density int, @Price int, @ColdBonus int, @ColdBonusMax decimal(4,1);
    SELECT @Density = [DensityGramsPerLiter], @Price = [PriceCopPerLiter],
           @ColdBonus = [ColdBonusCopPerLiter], @ColdBonusMax = [ColdBonusMaxTemperatureC]
    FROM [dbo].[MilkTypes] WHERE [Code] = 'VACA';

    INSERT INTO [dbo].[Trips] ([Id], [Route], [Plate], [MilkType], [CapacityLiters], [PayloadGrams], [LoadedLiters], [LoadedGrams])
    SELECT 'V-R07-1119', 'R07', truck.[Plate], 'VACA', truck.[CapacityLiters], CAST(truck.[PayloadKg] AS bigint) * 1000,
           (SELECT SUM(CAST([Liters] AS bigint)) FROM @Collections),
           (SELECT SUM(CAST([Liters] AS bigint)) * @Density FROM @Collections)
    FROM [dbo].[TankerTrucks] AS truck
    WHERE truck.[Plate] = 'TTR-412';

    INSERT INTO [dbo].[Collections] (
        [Id], [TripId], [Tank], [Farm], [MaskedFarmerId], [Status], [Reason], [HeightCm], [TemperatureC], [Antibiotic],
        [Liters], [Grams], [ValueCop], [MeasurementEnd], [RecordedAt], [ReceivedAt])
    SELECT c.[Id], 'V-R07-1119', c.[Tank], tank.[Farm], 'XXXX' + RIGHT(tank.[FarmerId], 4), 'Collected', NULL,
           c.[HeightCm], c.[TemperatureC], 'Negative', c.[Liters], CAST(c.[Liters] AS bigint) * @Density,
           CAST(c.[Liters] AS bigint) * (@Price + CASE WHEN c.[TemperatureC] <= @ColdBonusMax THEN @ColdBonus ELSE 0 END),
           DATEADD(MINUTE, -6, c.[RecordedAt]), c.[RecordedAt], c.[RecordedAt]
    FROM @Collections AS c
    JOIN [dbo].[FarmTanks] AS tank ON tank.[Code] = c.[Tank];

    COMMIT TRANSACTION;
END;
GO
