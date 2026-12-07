using Airline.Web.Data;
using Airline.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Services;

public sealed class BookingOperations(AirlineDb db)
{
    public async Task<IReadOnlyList<Seat>> SeatsAsync(Flight flight, int exceptTicket = 0)
    {
        var occupied = await db.Tickets.Where(t => t.FlightId == flight.Id && t.Id != exceptTicket &&
            t.Status != PaymentStatus.Cancelled).Select(t => t.Seat).ToListAsync();
        return Rules.SeatMap(flight.Aircraft, occupied.ToHashSet(StringComparer.Ordinal));
    }

    public async Task<Ticket> SaveAsync(int flightId, TicketForm form, int ticketId = 0)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var flight = await db.WithSchedule().SingleOrDefaultAsync(f => f.Id == flightId)
            ?? throw new RuleException("Перелёт не найден.");
        if (!Rules.IsBookable(flight.Status))
            throw new RuleException("Бронирование закрыто для этого перелёта.");
        if (form.Status is not (PaymentStatus.Pending or PaymentStatus.Paid))
            throw new RuleException("Для аннулирования используйте отдельное действие.");

        var ticket = ticketId == 0 ? new Ticket
        {
            FlightId = flightId,
            Number = $"AV-{Guid.NewGuid():N}"[..19].ToUpperInvariant()
        } : await db.Tickets.SingleOrDefaultAsync(t => t.Id == ticketId && t.FlightId == flightId)
            ?? throw new RuleException("Билет не найден.");

        if (ticket.Status == PaymentStatus.Cancelled)
            throw new RuleException("Аннулированный билет недоступен для изменения.");
        var seats = await SeatsAsync(flight, ticketId);
        var code = form.Seat.Trim().ToUpperInvariant();
        var seat = seats.SingleOrDefault(s => s.Code == code);
        if (seat is null || seat.Occupied)
            throw new RuleException("Выбранное место недоступно. Выберите свободное место.");

        if (ticketId == 0 || ticket.CabinClass != seat.Class || ticket.Baggage != form.Baggage || ticket.Meal != form.Meal)
            ticket.Price = Rules.Price(flight.Route.BasePrice, seat.Class, form.Baggage, form.Meal);
        ticket.Passenger = form.Passenger.Trim();
        ticket.Passport = form.Passport.Trim().ToUpperInvariant();
        ticket.CabinClass = seat.Class;
        ticket.Seat = seat.Code;
        ticket.Status = form.Status;
        ticket.Baggage = form.Baggage;
        ticket.Meal = form.Meal;

        if (ticketId == 0)
            db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ticket;
    }

    public async Task CancelAsync(Ticket ticket)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Entry(ticket).ReloadAsync();
        if (db.Entry(ticket).State == EntityState.Detached)
            throw new RuleException("Билет не найден.");
        var flight = await db.Flights.AsNoTracking().SingleAsync(f => f.Id == ticket.FlightId);
        if (flight.Status is FlightStatus.Departed or FlightStatus.Arrived)
            throw new RuleException("Аннулирование закрыто после вылета.");
        ticket.Status = PaymentStatus.Cancelled;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
