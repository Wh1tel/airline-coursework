using Airline.Web.Data;
using Airline.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Services;

public sealed class BoardQuery(AirlineDb db, TimeProvider clock)
{
    public async Task<BoardPage> ReadAsync(int? airportId, DateOnly? date, string? direction)
    {
        direction = direction is "arrivals" or "departures" ? direction : "all";
        var airports = await db.Airports.AsNoTracking().OrderBy(a => a.Code).ToListAsync();
        var airport = airports.FirstOrDefault(a => a.Id == airportId)
            ?? airports.FirstOrDefault(a => a.Code == "SVO") ?? airports.FirstOrDefault();
        if (airport is null)
            return new BoardPage(airports, null, date ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), direction, []);

        var zone = airport.TimeZoneId;
        var day = date ?? DateOnly.FromDateTime(Rules.Local(clock.GetUtcNow().UtcDateTime, zone));
        var start = Rules.DayStartUtc(day, zone);
        var end = Rules.DayStartUtc(day.AddDays(1), zone);
        var id = airport.Id;
        var flights = await db.WithSchedule().AsNoTracking()
            .Where(f => (f.Route.OriginId == id && f.DepartureUtc >= start && f.DepartureUtc < end) ||
                        (f.Route.DestinationId == id && f.ArrivalUtc >= start && f.ArrivalUtc < end))
            .ToListAsync();

        var rows = new List<BoardRow>();
        foreach (var flight in flights)
        {
            var arrival = flight.Route.DestinationId == id;
            if ((arrival && direction == "departures") || (!arrival && direction == "arrivals"))
                continue;
            var actual = arrival ? flight.ActualArrivalUtc : flight.ActualDepartureUtc;
            rows.Add(new BoardRow(flight, arrival, Rules.Local(arrival ? flight.ArrivalUtc : flight.DepartureUtc, zone),
                actual is null ? null : Rules.Local(actual.Value, zone)));
        }

        return new BoardPage(airports, airport, day, direction, rows.OrderBy(r => r.Planned).ToList());
    }
}
