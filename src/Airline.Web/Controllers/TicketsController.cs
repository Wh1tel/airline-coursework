using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public sealed class TicketsController(AirlineDb db, BookingOperations booking) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit(int flightId, int id)
    {
        var flight = await db.WithSchedule().AsNoTracking().SingleOrDefaultAsync(f => f.Id == flightId);
        if (flight is null)
            return NotFound();

        var form = new TicketForm();
        if (id != 0)
        {
            var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id && t.FlightId == flightId);
            if (ticket is null)
                return NotFound();

            if (ticket.Status == PaymentStatus.Cancelled)
                return RedirectToAction("Details", "Flights", new { id = flightId });
            form = new TicketForm
            {
                Passenger = ticket.Passenger, Passport = ticket.Passport, Seat = ticket.Seat,
                Status = ticket.Status, Baggage = ticket.Baggage, Meal = ticket.Meal
            };
        }

        if (!Rules.IsBookable(flight.Status))
            return RedirectToAction("Details", "Flights", new { id = flightId });
        return await RenderAsync(flight, id, form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int flightId, int id, TicketForm form)
    {
        var flight = await db.WithSchedule().AsNoTracking().SingleOrDefaultAsync(f => f.Id == flightId);
        if (flight is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                var ticket = await booking.SaveAsync(flightId, form, id);
                TempData["Notice"] = $"Билет {ticket.Number} сохранён.";
                return Back(flightId);
            }
            catch (RuleException error) { ModelState.AddModelError("", error.Message); }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteErrorCode: 19 })
            { ModelState.AddModelError("", "Запись изменилась. Проверьте уже занятые места."); }
        }

        return await RenderAsync(flight, id, form);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var ticket = await db.Tickets.FindAsync(id);
        if (ticket is null)
            return NotFound();
        try
        {
            await booking.CancelAsync(ticket);
            TempData["Notice"] = "Бронь аннулирована. Место снова доступно.";
        }
        catch (RuleException error) { TempData["Error"] = error.Message; }

        return Back(ticket.FlightId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
            return NotFound();
        var deleted = await db.Tickets.Where(t => t.Id == id && t.Status == PaymentStatus.Cancelled)
            .ExecuteDeleteAsync();
        if (deleted == 0)
            TempData["Error"] = "Сначала аннулируйте бронь.";
        else
            TempData["Notice"] = "Билет удалён.";
        return Back(ticket.FlightId);
    }

    private IActionResult Back(int flightId) => RedirectToAction("Details", "Flights", new { id = flightId }, "tickets");

    private async Task<IActionResult> RenderAsync(Flight flight, int id, TicketForm form)
    {
        ViewBag.Flight = flight;
        ViewBag.TicketId = id;
        ViewBag.Seats = await booking.SeatsAsync(flight, id);
        return View(form);
    }
}
