using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Tests;

public sealed class OperationsTests : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 12, 7);
    private static readonly TimeProvider Clock = new DemoClock();
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");
    private AirlineDb db = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        db = new AirlineDb(new DbContextOptionsBuilder<AirlineDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        await DemoData.InsertAsync(db, Clock);
        db.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        await db.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task CancellingReservationReleasesSeatAndKeepsTicketHistory()
    {
        var flight = await FindFlight("AV 306");
        var booking = new BookingOperations(db);
        var ticket = await booking.SaveAsync(flight.Id, Ticket("2A"));

        Assert.Equal(CabinClass.Business, ticket.CabinClass);
        Assert.Equal(15900, ticket.Price);
        await Assert.ThrowsAsync<RuleException>(() => booking.SaveAsync(flight.Id, Ticket("2a")));
        await booking.CancelAsync(ticket);
        Assert.Equal(PaymentStatus.Cancelled, ticket.Status);

        var replacement = await booking.SaveAsync(flight.Id, Ticket("2A"));
        Assert.NotEqual(ticket.Number, replacement.Number);
        Assert.Equal(2, await db.Tickets.CountAsync(t => t.FlightId == flight.Id && t.Seat == "2A"));
        Assert.Equal(1, await db.Tickets.CountAsync(t => t.FlightId == flight.Id &&
            t.Seat == "2A" && t.Status != PaymentStatus.Cancelled));
    }

    [Fact]
    public async Task DatabaseRejectsDuplicateActiveSeats()
    {
        var flight = await FindFlight("AV 306");
        db.Tickets.Add(new Ticket
        {
            Number = "DUPLICATE", FlightId = flight.Id, Passenger = "Демо", Passport = "DEMO1234",
            CabinClass = CabinClass.Business, Seat = "1A", Price = 100
        });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.IsType<SqliteException>(error.InnerException);
    }

    [Fact]
    public async Task NonBookableFlightRejectsReservation()
    {
        var flight = await FindFlight("AV 518");
        await Assert.ThrowsAsync<RuleException>(() => new BookingOperations(db).SaveAsync(flight.Id, Ticket("1A")));
    }

    [Fact]
    public async Task CrewChecksMedicalModelAndOverlappingAssignments()
    {
        var delayed = await FindFlight("AV 217");
        var currentlyBoarding = await FindFlight("AV 306");
        var boeingFlight = await FindFlight("AV 412");
        var people = await db.Employees.ToDictionaryAsync(e => e.Name);
        var ops = new FlightOperations(db);
        await ops.AssignAsync(delayed.Id, people["Александр Ветров"].Id);

        await Assert.ThrowsAsync<RuleException>(() =>
            ops.AssignAsync(currentlyBoarding.Id, people["Иван Орлов"].Id));
        var error = await Assert.ThrowsAsync<RuleException>(() =>
            ops.AssignAsync(boeingFlight.Id, people["Мария Лебедева"].Id));
        Assert.Contains("нет допуска", error.Message);
        error = await Assert.ThrowsAsync<RuleException>(() =>
            ops.AssignAsync(boeingFlight.Id, people["Александр Ветров"].Id));
        Assert.Contains("пересекающийся", error.Message);
    }

    [Fact]
    public async Task BoardUsesAirportLocalDateAndSeparatesArrivalsFromDepartures()
    {
        var airport = await db.Airports.SingleAsync(a => a.Code == "SVX");
        var service = new BoardQuery(db, Clock);
        var arrivals = await service.ReadAsync(airport.Id, Day, "arrivals");
        var row = Assert.Single(arrivals.Rows);
        Assert.Equal("AV 306", row.Flight.Route.Number);
        Assert.Equal(new TimeOnly(16, 40), TimeOnly.FromDateTime(row.Planned));
        Assert.True(row.Arrival);

        var departures = await service.ReadAsync(airport.Id, Day, "departures");
        Assert.Equal("AV 629", Assert.Single(departures.Rows).Flight.Route.Number);
    }

    private Task<Flight> FindFlight(string number) =>
        db.Flights.Include(f => f.Route).SingleAsync(f => f.Route.Number == number && f.Date == Day);

    private static TicketForm Ticket(string seat) =>
        new() { Seat = seat, Passenger = "Тестовый пассажир", Passport = "DEMO1234", Baggage = true };

    private sealed class DemoClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
    }
}
