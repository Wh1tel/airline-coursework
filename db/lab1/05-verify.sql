SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SELECT 'Airports' AS TableName, COUNT(*) AS [RowCount] FROM dbo.Airports
UNION ALL SELECT 'AircraftModels', COUNT(*) FROM dbo.AircraftModels
UNION ALL SELECT 'Employees', COUNT(*) FROM dbo.Employees
UNION ALL SELECT 'Aircraft', COUNT(*) FROM dbo.Aircraft
UNION ALL SELECT 'Routes', COUNT(*) FROM dbo.Routes
UNION ALL SELECT 'Flights', COUNT(*) FROM dbo.Flights
UNION ALL SELECT 'ModelApprovals', COUNT(*) FROM dbo.ModelApprovals
UNION ALL SELECT 'CrewAssignments', COUNT(*) FROM dbo.CrewAssignments
UNION ALL SELECT 'Tickets', COUNT(*) FROM dbo.Tickets;

IF (SELECT COUNT(*) FROM dbo.Airports) < 500 OR (SELECT COUNT(*) FROM dbo.Routes) < 20000
    THROW 50005, N'Недостаточный объём данных.', 1;

SELECT TOP (10) * FROM dbo.vRouteDirectory ORDER BY Number;
SELECT TOP (10) * FROM dbo.vFlightBoard ORDER BY Number;
SELECT TOP (10) * FROM dbo.vFlightLoad ORDER BY Number;

BEGIN TRANSACTION;
EXEC dbo.usp_AddAirport 'QZX', N'Проверочный аэропорт', N'Гомель', N'Беларусь', 'Europe/Minsk';
EXEC dbo.usp_SetRoutePrice 'TX00001', 5500;
EXEC dbo.usp_CancelTicket 'T-TX00001';
ROLLBACK;
