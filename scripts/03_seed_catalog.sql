USE [MilkCollectionDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

MERGE [dbo].[MilkTypes] AS target
USING (VALUES
    ('VACA', 1032, 2180, 30, 4.0, 6.0)
) AS source ([Code], [DensityGramsPerLiter], [PriceCopPerLiter], [ColdBonusCopPerLiter], [ColdBonusMaxTemperatureC], [MaxAcceptedTemperatureC])
ON target.[Code] = source.[Code]
WHEN NOT MATCHED THEN
    INSERT ([Code], [DensityGramsPerLiter], [PriceCopPerLiter], [ColdBonusCopPerLiter], [ColdBonusMaxTemperatureC], [MaxAcceptedTemperatureC])
    VALUES (source.[Code], source.[DensityGramsPerLiter], source.[PriceCopPerLiter], source.[ColdBonusCopPerLiter], source.[ColdBonusMaxTemperatureC], source.[MaxAcceptedTemperatureC]);

MERGE [dbo].[TankerTrucks] AS target
USING (VALUES
    ('TTR-412', 6000, 6150),
    ('TTS-385', 10000, 10300),
    ('TUB-209', 20000, 20500)
) AS source ([Plate], [CapacityLiters], [PayloadKg])
ON target.[Plate] = source.[Plate]
WHEN NOT MATCHED THEN
    INSERT ([Plate], [CapacityLiters], [PayloadKg])
    VALUES (source.[Plate], source.[CapacityLiters], source.[PayloadKg]);

MERGE [dbo].[FarmTanks] AS target
USING (VALUES
    ('T-0412', 'R07', N'Finca El Mortiño', '79456231'),
    ('T-0377', 'R07', N'Finca La Palma', '1032478560'),
    ('T-0215', 'R07', N'Finca Los Alisos', '52876340'),
    ('T-0101', 'R07', N'Finca Sintética 0101', '10000101'),
    ('T-0105', 'R07', N'Finca Sintética 0105', '10000105'),
    ('T-0118', 'R07', N'Finca Sintética 0118', '10000118'),
    ('T-0122', 'R07', N'Finca Sintética 0122', '10000122'),
    ('T-0130', 'R07', N'Finca Sintética 0130', '10000130'),
    ('T-0901', 'R03', N'Finca Sintética R03', '20000901')
) AS source ([Code], [Route], [Farm], [FarmerId])
ON target.[Code] = source.[Code]
WHEN NOT MATCHED THEN
    INSERT ([Code], [Route], [Farm], [FarmerId])
    VALUES (source.[Code], source.[Route], source.[Farm], source.[FarmerId]);

DECLARE @T0377Calibration TABLE ([HeightCm] decimal(5,1), [Liters] int);
INSERT INTO @T0377Calibration ([HeightCm], [Liters]) VALUES
    (15, 125), (25, 263), (35, 424), (45, 601), (55, 788), (65, 980),
    (75, 1172), (85, 1360), (95, 1539), (105, 1704), (115, 1847), (125, 1957);

MERGE [dbo].[CalibrationRows] AS target
USING (
    SELECT [TankCode], [HeightCm], [Liters] FROM (VALUES
        ('T-0412', 15, 98), ('T-0412', 25, 205), ('T-0412', 35, 328), ('T-0412', 45, 461), ('T-0412', 55, 599),
        ('T-0412', 65, 737), ('T-0412', 75, 870), ('T-0412', 85, 993), ('T-0412', 95, 1099), ('T-0412', 105, 1178),
        ('T-0215', 15, 156), ('T-0215', 25, 329), ('T-0215', 35, 533), ('T-0215', 45, 758), ('T-0215', 55, 998),
        ('T-0215', 65, 1248), ('T-0215', 75, 1502), ('T-0215', 85, 1756), ('T-0215', 95, 2006), ('T-0215', 105, 2246),
        ('T-0215', 115, 2471), ('T-0215', 125, 2675), ('T-0215', 135, 2848), ('T-0215', 145, 2973)
    ) AS explicitRows ([TankCode], [HeightCm], [Liters])
    UNION ALL
    SELECT tanks.[TankCode], calibration.[HeightCm], calibration.[Liters]
    FROM (VALUES ('T-0377'), ('T-0101'), ('T-0105'), ('T-0118'), ('T-0122'), ('T-0130'), ('T-0901')) AS tanks ([TankCode])
    CROSS JOIN @T0377Calibration AS calibration
) AS source
ON target.[TankCode] = source.[TankCode] AND target.[HeightCm] = source.[HeightCm]
WHEN NOT MATCHED THEN
    INSERT ([TankCode], [HeightCm], [Liters])
    VALUES (source.[TankCode], source.[HeightCm], source.[Liters]);

COMMIT TRANSACTION;
GO
