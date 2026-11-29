USE [MilkCollectionDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

MERGE [dbo].[Users] AS target
USING (VALUES
    ('7a1c2f3e-0001-4c5b-9a00-000000000001', 'recolector.r07', '$2a$12$R3niYdTd5pZnS9jwGJe3xOkNdpt.rBm.Z5FSmzoWCl4cEOm7ub6Y2', 'RECOLECTOR', 'R07'),
    ('7a1c2f3e-0002-4c5b-9a00-000000000002', 'coordinador.r07', '$2a$12$V5fD4bLARzRlMof.3BdPSeDMVfsBaanSxCMLDtZTrXVkUfPeRKASG', 'COORDINADOR_ACOPIO', 'R07'),
    ('7a1c2f3e-0003-4c5b-9a00-000000000003', 'recolector.r03', '$2a$12$xzb4EbDME8ZLD4zR4.Q.w.3cyOgXxeuv2o/kUUX/uTp/pPHyObn6C', 'RECOLECTOR', 'R03')
) AS source ([Id], [Username], [PasswordHash], [Role], [Route])
ON target.[Username] = source.[Username]
WHEN NOT MATCHED THEN
    INSERT ([Id], [Username], [PasswordHash], [Role], [Route], [IsActive], [CreatedAt])
    VALUES (source.[Id], source.[Username], source.[PasswordHash], source.[Role], source.[Route], 1, SYSDATETIMEOFFSET());

COMMIT TRANSACTION;
GO
