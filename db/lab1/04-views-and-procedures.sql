SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO
CREATE OR ALTER VIEW dbo.vRouteDirectory
AS
SELECT r.Id, r.Number, a.Code AS Origin, b.Code AS Destination, r.Departure, r.Arrival, r.BasePrice
FROM dbo.Routes r JOIN dbo.Airports a ON a.Id = r.OriginId
JOIN dbo.Airports b ON b.Id = r.DestinationId;
GO
CREATE OR ALTER VIEW dbo.vFlightBoard
AS
SELECT f.Id, r.Number, r.Origin, r.Destination, a.Registration, f.[Date],
       f.DepartureUtc, f.ArrivalUtc, f.Status
FROM dbo.Flights f JOIN dbo.vRouteDirectory r ON r.Id = f.RouteId
JOIN dbo.Aircraft a ON a.Id = f.AircraftId;
GO
CREATE OR ALTER VIEW dbo.vFlightLoad
AS
SELECT f.Id, r.Number, f.[Date], a.BusinessSeats, a.EconomySeats,
       SUM(CASE WHEN t.CabinClass = 0 THEN 1 ELSE 0 END) AS BusinessOccupied,
       SUM(CASE WHEN t.CabinClass = 1 THEN 1 ELSE 0 END) AS EconomyOccupied
FROM dbo.Flights f JOIN dbo.Routes r ON r.Id = f.RouteId
JOIN dbo.Aircraft a ON a.Id = f.AircraftId
LEFT JOIN dbo.Tickets t ON t.FlightId = f.Id AND t.Status <> 'Cancelled'
GROUP BY f.Id, r.Number, f.[Date], a.BusinessSeats, a.EconomySeats;
GO
CREATE OR ALTER PROCEDURE dbo.usp_AddAirport
    @Code nvarchar(3), @Name nvarchar(120), @City nvarchar(80),
    @Country nvarchar(80), @TimeZoneId nvarchar(80)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Airports (Code, Name, City, Country, TimeZoneId)
        OUTPUT INSERTED.Id, INSERTED.Code
        VALUES (UPPER(@Code), @Name, @City, @Country, @TimeZoneId);
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_SetRoutePrice @Number nvarchar(16), @BasePrice int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Routes SET BasePrice = @BasePrice
        OUTPUT INSERTED.Number, INSERTED.BasePrice
        WHERE Number = @Number;
    IF @@ROWCOUNT = 0 THROW 50003, N'Маршрут не найден.', 1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_CancelTicket @Number nvarchar(24)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tickets SET Status = 'Cancelled'
        OUTPUT INSERTED.Number, INSERTED.Status
        WHERE Number = @Number AND Status <> 'Cancelled';
    IF @@ROWCOUNT = 0 THROW 50004, N'Активный билет не найден.', 1;
END;
GO
