using Airline.Web.Controllers;
using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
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
    public async Task BookingNormalizesPassengerDataAndRecordsPayment()
    {
        var flight = await FindFlight("AV 306");
        var form = Ticket(" 2a ");
        form.Passenger = "  Тестовый пассажир  ";
        form.Passport = " demo1234 ";
        form.Status = PaymentStatus.Paid;

        var ticket = await new BookingOperations(db).SaveAsync(flight.Id, form);

        var stored = await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal("2A", stored.Seat);
        Assert.Equal("Тестовый пассажир", stored.Passenger);
        Assert.Equal("DEMO1234", stored.Passport);
        Assert.Equal(PaymentStatus.Paid, stored.Status);
    }

    [Fact]
    public async Task BookingRejectsSeatOutsideAircraftLayout()
    {
        var flight = await FindFlight("AV 306");

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new BookingOperations(db).SaveAsync(flight.Id, Ticket("99A")));

        Assert.Contains("Выбранное место недоступно", error.Message);
        Assert.False(await db.Tickets.AnyAsync(t => t.FlightId == flight.Id && t.Seat == "99A"));
    }

    [Fact]
    public async Task CancelledTicketCannotBeRestoredByEditing()
    {
        var flight = await FindFlight("AV 306");
        var booking = new BookingOperations(db);
        var ticket = await booking.SaveAsync(flight.Id, Ticket("2A"));
        await booking.CancelAsync(ticket);

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            booking.SaveAsync(flight.Id, Ticket("2A"), ticket.Id));

        Assert.Contains("Аннулированный билет недоступен", error.Message);
        var stored = await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(PaymentStatus.Cancelled, stored.Status);
    }

    [Fact]
    public async Task CancellationAfterDepartureKeepsPaidTicket()
    {
        var flight = await FindFlight("AV 306");
        var booking = new BookingOperations(db);
        var form = Ticket("2A");
        form.Status = PaymentStatus.Paid;
        var ticket = await booking.SaveAsync(flight.Id, form);
        var departure = EditFlight(flight, FlightStatus.Departed);
        departure.ActualDeparture = Day.ToDateTime(new TimeOnly(12, 20));
        await new FlightOperations(db).SaveAsync(departure, flight.Id);

        var error = await Assert.ThrowsAsync<RuleException>(() => booking.CancelAsync(ticket));

        Assert.Contains("Аннулирование закрыто после вылета", error.Message);
        var stored = await db.Tickets.AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(PaymentStatus.Paid, stored.Status);
    }

    [Fact]
    public async Task FlightDetailsShowOccupancyByClassAndRetainCancelledTicketHistory()
    {
        var flight = await FindFlight("AV 306");
        var ticket = await db.Tickets.SingleAsync(t => t.FlightId == flight.Id && t.Seat == "1A");
        await new BookingOperations(db).CancelAsync(ticket);
        var controller = new FlightsController(db, new FlightOperations(db));

        var view = Assert.IsType<ViewResult>(await controller.Details(flight.Id));
        var model = Assert.IsType<FlightDetail>(view.Model);

        Assert.Equal(12, model.Seats.Count(s => s.Class == CabinClass.Business));
        Assert.Equal(48, model.Seats.Count(s => s.Class == CabinClass.Economy));
        Assert.Equal(2, model.Seats.Count(s => s.Class == CabinClass.Business && s.Occupied));
        Assert.Equal(12, model.Seats.Count(s => s.Class == CabinClass.Economy && s.Occupied));
        Assert.False(Assert.Single(model.Seats, s => s.Code == "1A").Occupied);
        Assert.Equal(PaymentStatus.Cancelled, Assert.Single(model.Tickets, t => t.Id == ticket.Id).Status);
    }

    [Fact]
    public async Task MovingReservationToAnotherClassRecalculatesPriceAndReleasesOriginalSeat()
    {
        var flight = await FindFlight("AV 306");
        var booking = new BookingOperations(db);
        var ticket = await booking.SaveAsync(flight.Id, Ticket("2A"));
        var number = ticket.Number;
        var availableSeats = await booking.SeatsAsync(flight);
        var economySeat = availableSeats.First(seat => seat.Class == CabinClass.Economy && !seat.Occupied);
        var form = Ticket(economySeat.Code);
        form.Baggage = false;
        form.Meal = true;

        await booking.SaveAsync(flight.Id, form, ticket.Id);

        db.ChangeTracker.Clear();
        var stored = await db.Tickets.SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(number, stored.Number);
        Assert.Equal(economySeat.Code, stored.Seat);
        Assert.Equal(CabinClass.Economy, stored.CabinClass);
        Assert.Equal(flight.Route.BasePrice + 600, stored.Price);
        var seats = await booking.SeatsAsync(flight);
        Assert.False(Assert.Single(seats, seat => seat.Code == "2A").Occupied);
        Assert.True(Assert.Single(seats, seat => seat.Code == economySeat.Code).Occupied);
    }

    [Fact]
    public async Task MovingReservationToOccupiedSeatLeavesOriginalBookingInPlace()
    {
        var flight = await FindFlight("AV 306");
        var booking = new BookingOperations(db);
        var ticket = await booking.SaveAsync(flight.Id, Ticket("2A"));

        await Assert.ThrowsAsync<RuleException>(() => booking.SaveAsync(flight.Id, Ticket("1A"), ticket.Id));

        db.ChangeTracker.Clear();
        var stored = await db.Tickets.SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal("2A", stored.Seat);
        Assert.Equal(PaymentStatus.Pending, stored.Status);
    }

    [Fact]
    public async Task ActiveTicketsPreventChangingFlightDate()
    {
        var flight = await FindFlight("AV 306");
        var form = new FlightForm
        {
            RouteId = flight.RouteId, AircraftId = flight.AircraftId,
            Date = Day.AddDays(1), Status = flight.Status
        };

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new FlightOperations(db).SaveAsync(form, flight.Id));

        Assert.Contains("Активные билеты", error.Message);
        db.ChangeTracker.Clear();
        Assert.Equal(Day, (await FindFlight("AV 306")).Date);
    }

    [Fact]
    public async Task ArrivedFlightRequiresActualArrivalTime()
    {
        var flight = await FindFlight("AV 306");
        var form = new FlightForm
        {
            RouteId = flight.RouteId, AircraftId = flight.AircraftId, Date = Day,
            Status = FlightStatus.Arrived, ActualDeparture = Day.ToDateTime(new TimeOnly(12, 15))
        };

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new FlightOperations(db).SaveAsync(form, flight.Id));

        Assert.Contains("фактическое время прилёта", error.Message);
        db.ChangeTracker.Clear();
        var stored = await FindFlight("AV 306");
        Assert.Equal(FlightStatus.Boarding, stored.Status);
        Assert.Null(stored.ActualDepartureUtc);
        Assert.Null(stored.ActualArrivalUtc);
    }

    [Fact]
    public async Task ScheduledAircraftCannotChangeSeatLayout()
    {
        var flight = await FindFlight("AV 306");
        var aircraft = await db.Aircraft.SingleAsync(a => a.Id == flight.AircraftId);
        var originalSeats = aircraft.BusinessSeats;
        aircraft.BusinessSeats++;

        var error = await Assert.ThrowsAsync<RuleException>(() => new CatalogRules(db, Clock).ValidateAsync(aircraft));

        Assert.Contains("схема мест закреплены за перелётами", error.Message);
        db.ChangeTracker.Clear();
        Assert.Equal(originalSeats, (await db.Aircraft.SingleAsync(a => a.Id == flight.AircraftId)).BusinessSeats);
    }

    [Fact]
    public async Task AircraftCannotBeAssignedToOverlappingFlights()
    {
        var boarding = await FindFlight("AV 306");
        var scheduled = await FindFlight("AV 412");
        var form = EditFlight(scheduled, scheduled.Status);
        form.AircraftId = boarding.AircraftId;

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new FlightOperations(db).SaveAsync(form, scheduled.Id));

        Assert.Contains("Самолёт назначен на пересекающийся перелёт", error.Message);
        var stored = await db.Flights.AsNoTracking().SingleAsync(f => f.Id == scheduled.Id);
        Assert.NotEqual(boarding.AircraftId, stored.AircraftId);
    }

    [Fact]
    public async Task CancelledFlightDoesNotBlockAircraftReassignment()
    {
        var boarding = await FindFlight("AV 306");
        var scheduled = await FindFlight("AV 412");
        var operations = new FlightOperations(db);
        await operations.SaveAsync(EditFlight(boarding, FlightStatus.Cancelled), boarding.Id);
        var form = EditFlight(scheduled, scheduled.Status);
        form.AircraftId = boarding.AircraftId;

        await operations.SaveAsync(form, scheduled.Id);

        var stored = await db.Flights.AsNoTracking().SingleAsync(f => f.Id == scheduled.Id);
        Assert.Equal(boarding.AircraftId, stored.AircraftId);
        Assert.Equal(FlightStatus.Scheduled, stored.Status);
    }

    [Fact]
    public async Task ActualFlightTimesUseTheTimeZoneOfEachAirport()
    {
        var flight = await FindFlight("AV 306");
        var form = EditFlight(flight, FlightStatus.Arrived);
        form.ActualDeparture = Day.ToDateTime(new TimeOnly(12, 20));
        form.ActualArrival = Day.ToDateTime(new TimeOnly(16, 50));

        await new FlightOperations(db).SaveAsync(form, flight.Id);

        var stored = await db.Flights.AsNoTracking().SingleAsync(f => f.Id == flight.Id);
        Assert.Equal(FlightStatus.Arrived, stored.Status);
        Assert.Equal(Day.ToDateTime(new TimeOnly(9, 20)), stored.ActualDepartureUtc);
        Assert.Equal(Day.ToDateTime(new TimeOnly(11, 50)), stored.ActualArrivalUtc);
    }

    [Fact]
    public async Task AircraftUnderMaintenanceCannotBeAssignedToNewFlight()
    {
        var cancelled = await FindFlight("AV 518");
        var aircraft = await db.Aircraft.SingleAsync(a => a.Id == cancelled.AircraftId);
        aircraft.Status = AircraftStatus.Maintenance;
        await db.SaveChangesAsync();
        var form = EditFlight(cancelled, FlightStatus.Scheduled);
        form.Date = Day.AddDays(1);

        var error = await Assert.ThrowsAsync<RuleException>(() => new FlightOperations(db).SaveAsync(form));

        Assert.Contains("требуется самолёт в строю", error.Message);
        Assert.False(await db.Flights.AnyAsync(f => f.RouteId == form.RouteId && f.Date == form.Date));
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
    public async Task CrewMemberCannotBeAssignedTwiceToTheSameFlight()
    {
        var flight = await FindFlight("AV 306");
        var assignment = await db.CrewAssignments.FirstAsync(c => c.FlightId == flight.Id);

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new FlightOperations(db).AssignAsync(flight.Id, assignment.EmployeeId));

        Assert.Contains("Сотрудник уже в экипаже", error.Message);
        Assert.Equal(1, await db.CrewAssignments.CountAsync(c =>
            c.FlightId == flight.Id && c.EmployeeId == assignment.EmployeeId));
    }

    [Fact]
    public async Task CrewCannotBeAssignedToCancelledFlight()
    {
        var flight = await FindFlight("AV 518");
        var employee = await db.Employees.SingleAsync(e => e.Name == "Мария Лебедева");

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new FlightOperations(db).AssignAsync(flight.Id, employee.Id));

        Assert.Contains("Назначение доступно для готовящихся к вылету перелётов", error.Message);
        Assert.False(await db.CrewAssignments.AnyAsync(c => c.FlightId == flight.Id));
    }

    [Fact]
    public async Task ScheduledCrewMemberMustKeepRequiredModelApproval()
    {
        var flight = await db.WithSchedule().SingleAsync(f => f.Route.Number == "AV 306" && f.Date == Day);
        var assignment = await db.CrewAssignments.FirstAsync(c => c.FlightId == flight.Id);

        var error = await Assert.ThrowsAsync<RuleException>(() =>
            new CatalogRules(db, Clock).ValidateApprovalRemovalAsync(assignment.EmployeeId, flight.Aircraft.ModelId));

        Assert.Contains("Допуск необходим для назначенного перелёта", error.Message);
        Assert.True(await db.ModelApprovals.AnyAsync(a =>
            a.EmployeeId == assignment.EmployeeId && a.ModelId == flight.Aircraft.ModelId));
    }

    [Fact]
    public async Task MedicalApprovalCannotBeShortenedBeforeAssignedFlightEnds()
    {
        var flight = await FindFlight("AV 306");
        var employee = await db.Employees.SingleAsync(e => e.Name == "Мария Лебедева");
        var originalExpiry = employee.MedicalValidThrough;
        employee.MedicalValidThrough = flight.Date.AddDays(-1);

        var error = await Assert.ThrowsAsync<RuleException>(() => new CatalogRules(db, Clock).ValidateAsync(employee));

        Assert.Contains("Новый срок меддопуска не покрывает назначенные перелёты", error.Message);
        var stored = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == employee.Id);
        Assert.Equal(originalExpiry, stored.MedicalValidThrough);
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

    [Fact]
    public async Task BoardDefaultDateUsesAirportLocalClockAfterMidnight()
    {
        var airport = await db.Airports.SingleAsync(a => a.Code == "SVX");
        var clock = new DemoClock(new DateTimeOffset(2026, 12, 7, 20, 0, 0, TimeSpan.Zero));

        var board = await new BoardQuery(db, clock).ReadAsync(airport.Id, null, "arrivals");

        Assert.Equal(Day.AddDays(1), board.Date);
        var row = Assert.Single(board.Rows);
        Assert.Equal("AV 306", row.Flight.Route.Number);
        Assert.Equal(Day.AddDays(1).ToDateTime(new TimeOnly(16, 40)), row.Planned);
    }

    [Fact]
    public async Task BoardPlacesMidnightArrivalOnlyOnTheNewLocalDay()
    {
        var airport = await db.Airports.SingleAsync(a => a.Code == "SVX");
        var flight = await FindFlight("AV 306");
        flight.ArrivalUtc = new DateTime(2026, 12, 7, 19, 0, 0, DateTimeKind.Utc);
        await db.SaveChangesAsync();
        var service = new BoardQuery(db, Clock);

        var departureDay = await service.ReadAsync(airport.Id, Day, "arrivals");
        var arrivalDay = await service.ReadAsync(airport.Id, Day.AddDays(1), "arrivals");

        Assert.DoesNotContain(departureDay.Rows, row => row.Flight.Id == flight.Id);
        var arrival = Assert.Single(arrivalDay.Rows, row => row.Flight.Id == flight.Id);
        Assert.Equal(Day.AddDays(1).ToDateTime(TimeOnly.MinValue), arrival.Planned);
        Assert.Equal(flight.Id, arrivalDay.Rows[0].Flight.Id);
    }

    private Task<Flight> FindFlight(string number) =>
        db.Flights.Include(f => f.Route).SingleAsync(f => f.Route.Number == number && f.Date == Day);

    private static TicketForm Ticket(string seat) =>
        new() { Seat = seat, Passenger = "Тестовый пассажир", Passport = "DEMO1234", Baggage = true };

    private static FlightForm EditFlight(Flight flight, FlightStatus status) =>
        new() { RouteId = flight.RouteId, AircraftId = flight.AircraftId, Date = flight.Date, Status = status };

    private sealed class DemoClock(DateTimeOffset utcNow) : TimeProvider
    {
        public DemoClock() : this(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero)) { }

        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
