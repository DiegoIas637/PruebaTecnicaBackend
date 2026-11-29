USE [MilkCollectionDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @HistoryCollections int = 40000;
DECLARE @CollectionsPerTrip int = 60;
DECLARE @PerformanceTrips int = 21;

BEGIN TRANSACTION;

;WITH numbers AS (
    SELECT TOP (@PerformanceTrips) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects
)
INSERT INTO [dbo].[Trips] ([Id], [Route], [Plate], [MilkType], [CapacityLiters], [PayloadGrams], [LoadedLiters], [LoadedGrams])
SELECT 'V-PERF-' + RIGHT('00' + CAST(n AS varchar(3)), 2), 'R07', 'TUB-209', 'VACA', 20000, 20500000, 0, 0
FROM numbers
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Trips] t WHERE t.[Id] = 'V-PERF-' + RIGHT('00' + CAST(n AS varchar(3)), 2));

IF NOT EXISTS (SELECT 1 FROM [dbo].[Trips] WHERE [Id] LIKE 'V-HIST-%')
BEGIN
    DECLARE @Trips int = CEILING(@HistoryCollections * 1.0 / @CollectionsPerTrip);
    DECLARE @Start datetimeoffset(0) = DATEADD(DAY, -400, SYSDATETIMEOFFSET());

    ;WITH numbers AS (
        SELECT TOP (@Trips) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n
        FROM sys.all_objects a CROSS JOIN sys.all_objects b
    )
    INSERT INTO [dbo].[Trips] ([Id], [Route], [Plate], [MilkType], [CapacityLiters], [PayloadGrams], [LoadedLiters], [LoadedGrams])
    SELECT 'V-HIST-' + RIGHT('0000' + CAST(n AS varchar(5)), 4), 'R03', 'TUB-209', 'VACA', 20000, 20500000, 0, 0
    FROM numbers;

    ;WITH numbers AS (
        SELECT TOP (@HistoryCollections) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n
        FROM sys.all_objects a CROSS JOIN sys.all_objects b
    )
    INSERT INTO [dbo].[Collections] (
        [Id], [TripId], [Tank], [Farm], [MaskedFarmerId], [Status], [Reason], [HeightCm], [TemperatureC], [Antibiotic],
        [Liters], [Grams], [ValueCop], [MeasurementEnd], [RecordedAt], [ReceivedAt])
    SELECT NEWID(),
           'V-HIST-' + RIGHT('0000' + CAST(n / @CollectionsPerTrip AS varchar(5)), 4),
           'T-0901', N'Finca Sintética R03', 'XXXX0901', 'Collected', NULL, 15.0, 4.2, 'Negative',
           125, 125 * 1032, 125 * 2180,
           DATEADD(MINUTE, n * 7, @Start), DATEADD(MINUTE, n * 7 + 3, @Start), DATEADD(MINUTE, n * 7 + 4, @Start)
    FROM numbers;

    UPDATE trip
    SET [LoadedLiters] = totals.[Liters], [LoadedGrams] = totals.[Grams]
    FROM [dbo].[Trips] AS trip
    JOIN (
        SELECT [TripId], SUM(CAST([Liters] AS bigint)) AS [Liters], SUM([Grams]) AS [Grams]
        FROM [dbo].[Collections]
        WHERE [TripId] LIKE 'V-HIST-%'
        GROUP BY [TripId]
    ) AS totals ON totals.[TripId] = trip.[Id];
END;

COMMIT TRANSACTION;
GO
