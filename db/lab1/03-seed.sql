SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.Airports)
    THROW 50001, N'Для генерации выберите новую учебную базу.', 1;

SELECT TOP (20000) CONVERT(int, ROW_NUMBER() OVER (ORDER BY a.object_id, b.n)) AS n
INTO #Numbers
FROM sys.all_objects AS a
CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15),(16),
                   (17),(18),(19),(20),(21),(22),(23),(24),(25),(26),(27),(28),(29),(30),(31),(32)) AS b(n)
ORDER BY a.object_id, b.n;

IF (SELECT COUNT(*) FROM #Numbers) < 20000
    THROW 50002, N'Не удалось сформировать последовательность из 20 000 чисел.', 1;

DECLARE @Date date = '20261120';

INSERT dbo.Airports (Code, Name, City, Country, TimeZoneId)
SELECT CONCAT('X', CHAR(65 + (n-1)/26), CHAR(65 + (n-1)%26)),
       CONCAT(N'Учебный аэропорт ', n), CONCAT(N'Учебный город ', n),
       CASE WHEN n % 2 = 0 THEN N'Беларусь' ELSE N'Россия' END, 'Europe/Minsk'
FROM #Numbers WHERE n <= 500;

INSERT dbo.AircraftModels (Name)
SELECT CONCAT(N'Учебная модель ', n) FROM #Numbers WHERE n <= 500;

INSERT dbo.Employees (Name, Position, Qualification, MedicalValidThrough, FlightHours)
SELECT CONCAT(N'Учебный сотрудник ', n), N'Пилот', N'Учебный допуск', '20271231', 300 + n
FROM #Numbers WHERE n <= 500;

SELECT ROW_NUMBER() OVER (ORDER BY Id) AS n, Id INTO #Airport FROM dbo.Airports;
SELECT ROW_NUMBER() OVER (ORDER BY Id) AS n, Id INTO #Model FROM dbo.AircraftModels;
SELECT ROW_NUMBER() OVER (ORDER BY Id) AS n, Id INTO #Employee FROM dbo.Employees;

INSERT dbo.Aircraft (Registration, ModelId, RangeKm, BusinessSeats, EconomySeats, Status, LastMaintenance)
SELECT CONCAT('SIM-', FORMAT(s.n, '00000', 'en-US')), m.Id, 5000, 8, 48, 0, '20261101'
FROM #Numbers s JOIN #Model m ON m.n = (s.n-1)%500+1;

INSERT dbo.Routes (Number, OriginId, DestinationId, Departure, Arrival, ArrivalDayOffset, BasePrice)
SELECT CONCAT('TX', FORMAT(s.n, '00000', 'en-US')), a.Id, b.Id, '10:00', '12:00', 0, 4000 + s.n % 9 * 100
FROM #Numbers s
JOIN #Airport a ON a.n = (s.n-1)%500+1
JOIN #Airport b ON b.n = s.n%500+1;

INSERT dbo.ModelApprovals (EmployeeId, ModelId)
SELECT e.Id, m.Id FROM #Numbers s
JOIN #Employee e ON e.n = (s.n-1)%500+1
JOIN #Model m ON m.n = ((s.n-1)%500+(s.n-1)/500)%500+1;

INSERT dbo.Flights (RouteId, [Date], AircraftId, Status, DepartureUtc, ArrivalUtc)
SELECT r.Id, d.DepartureDate, a.Id, CASE s.n % 10 WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 5 ELSE 0 END,
       DATEADD(hour, 7, CONVERT(datetime2, d.DepartureDate)),
       DATEADD(hour, 9, CONVERT(datetime2, d.DepartureDate))
FROM #Numbers s
JOIN dbo.Routes r ON r.Number = CONCAT('TX', FORMAT(s.n, '00000', 'en-US'))
JOIN dbo.Aircraft a ON a.Registration = CONCAT('SIM-', FORMAT(s.n, '00000', 'en-US'))
CROSS APPLY (VALUES (DATEADD(day, (s.n-1)/500, @Date))) AS d(DepartureDate);

INSERT dbo.CrewAssignments (FlightId, EmployeeId)
SELECT f.Id, e.Id
FROM dbo.Flights f JOIN dbo.Aircraft a ON a.Id = f.AircraftId
JOIN #Model m ON m.Id = a.ModelId JOIN #Employee e ON e.n = m.n;

INSERT dbo.Tickets (Number, FlightId, Passenger, Passport, CabinClass, Seat, Price, Status, Baggage, Meal)
SELECT CONCAT('T-', r.Number), f.Id, CONCAT(N'Учебный пассажир ', r.Number),
       CONCAT('TEST-', r.Number), 1, '3A', r.BasePrice,
       CASE f.Status WHEN 5 THEN 'Cancelled' ELSE 'Paid' END, 0, 0
FROM dbo.Flights f JOIN dbo.Routes r ON r.Id = f.RouteId;

DROP TABLE #Numbers, #Airport, #Model, #Employee;
COMMIT;
GO
