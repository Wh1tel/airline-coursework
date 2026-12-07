using Airline.Web.Data;
using Airline.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Services;

public sealed class FlightOperations(AirlineDb db)
{
    public async Task<Flight> SaveAsync(FlightForm form, int id = 0)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var flight = id == 0 ? new Flight() : await db.WithSchedule().Include(f => f.Crew)
            .SingleOrDefaultAsync(f => f.Id == id) ?? throw new RuleException("Перелёт не найден.");
        var route = await db.Routes.Include(r => r.Origin).Include(r => r.Destination)
            .SingleOrDefaultAsync(r => r.Id == form.RouteId) ?? throw new RuleException("Выберите рейс.");
        var aircraft = await db.Aircraft.FindAsync(form.AircraftId) ?? throw new RuleException("Выберите самолёт.");
        var scheduleChanged = flight.RouteId != route.Id || flight.Date != form.Date;
        var aircraftChanged = flight.AircraftId != aircraft.Id;
        if ((aircraftChanged || Rules.IsBookable(form.Status)) && aircraft.Status != AircraftStatus.Active)
            throw new RuleException("Для этого перелёта требуется самолёт в строю.");

        if (id != 0 && (scheduleChanged || aircraftChanged) &&
            await db.Tickets.AnyAsync(t => t.FlightId == id && t.Status != PaymentStatus.Cancelled))
        {
            if (scheduleChanged || flight.Aircraft.BusinessSeats != aircraft.BusinessSeats ||
                flight.Aircraft.EconomySeats != aircraft.EconomySeats)
                throw new RuleException("Активные билеты закреплены за расписанием и схемой салона.");
        }

        if (scheduleChanged)
        {
            flight.DepartureUtc = Rules.ToUtc(form.Date, route.Departure, route.Origin.TimeZoneId);
            flight.ArrivalUtc = Rules.ToUtc(form.Date.AddDays(route.ArrivalDayOffset), route.Arrival, route.Destination.TimeZoneId);
        }

        if (flight.ArrivalUtc <= flight.DepartureUtc)
            throw new RuleException("Плановый прилёт должен быть позже вылета. Проверьте расписание рейса и смещение даты.");

        flight.ActualDepartureUtc = ToUtc(form.ActualDeparture, route.Origin);
        flight.ActualArrivalUtc = ToUtc(form.ActualArrival, route.Destination);
        if (form.Status is FlightStatus.Departed or FlightStatus.Arrived && flight.ActualDepartureUtc is null)
            throw new RuleException("Укажите фактическое время вылета.");
        if (form.Status == FlightStatus.Arrived && flight.ActualArrivalUtc is null)
            throw new RuleException("Укажите фактическое время прилёта.");
        if (flight.ActualArrivalUtc is not null &&
            (flight.ActualDepartureUtc is null || flight.ActualArrivalUtc <= flight.ActualDepartureUtc))
            throw new RuleException("Фактический прилёт должен быть позже фактического вылета.");
        if (Rules.IsBookable(form.Status) && flight.ActualDepartureUtc is not null)
            throw new RuleException("Для вылетевшего перелёта укажите соответствующий статус.");

        flight.Route = route;
        flight.Aircraft = aircraft;
        flight.Date = form.Date;
        flight.Status = form.Status;

        if (flight.Status != FlightStatus.Cancelled)
        {
            var start = flight.DepartureUtc;
            var end = flight.ArrivalUtc;
            if (await db.Flights.AnyAsync(f => f.Id != id && f.AircraftId == aircraft.Id &&
                f.Status != FlightStatus.Cancelled && start < f.ArrivalUtc && f.DepartureUtc < end))
                throw new RuleException("Самолёт назначен на пересекающийся перелёт.");

            foreach (var member in flight.Crew)
                await ValidateMemberAsync(flight, member.EmployeeId);
        }

        if (id == 0)
            db.Flights.Add(flight);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return flight;
    }

    public async Task AssignAsync(int flightId, int employeeId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var flight = await db.WithSchedule().SingleOrDefaultAsync(f => f.Id == flightId)
            ?? throw new RuleException("Перелёт не найден.");
        if (!Rules.IsBookable(flight.Status))
            throw new RuleException("Назначение доступно для готовящихся к вылету перелётов.");
        if (await db.CrewAssignments.AnyAsync(c => c.FlightId == flightId && c.EmployeeId == employeeId))
            throw new RuleException("Сотрудник уже в экипаже.");
        await ValidateMemberAsync(flight, employeeId);
        db.CrewAssignments.Add(new CrewAssignment { FlightId = flightId, EmployeeId = employeeId });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task ValidateMemberAsync(Flight flight, int employeeId)
    {
        var employee = await db.Employees.FindAsync(employeeId) ?? throw new RuleException("Выберите сотрудника.");
        var approved = await db.ModelApprovals.AnyAsync(a => a.EmployeeId == employeeId &&
            a.ModelId == flight.Aircraft.ModelId);
        var overlaps = await db.CrewAssignments.AnyAsync(c => c.EmployeeId == employeeId &&
            c.FlightId != flight.Id && c.Flight.Status != FlightStatus.Cancelled &&
            flight.DepartureUtc < c.Flight.ArrivalUtc && c.Flight.DepartureUtc < flight.ArrivalUtc);
        Rules.ValidateCrewMember(employee, DutyEnd(flight), approved, overlaps);
    }

    public static DateOnly DutyEnd(Flight flight)
    {
        var arrivalDate = DateOnly.FromDateTime(Rules.Local(flight.ArrivalUtc, flight.Route.Destination.TimeZoneId));
        return arrivalDate > flight.Date ? arrivalDate : flight.Date;
    }

    private static DateTime? ToUtc(DateTime? local, Airport airport)
        => local is null ? null : Rules.ToUtc(DateOnly.FromDateTime(local.Value),
            TimeOnly.FromDateTime(local.Value), airport.TimeZoneId);
}
