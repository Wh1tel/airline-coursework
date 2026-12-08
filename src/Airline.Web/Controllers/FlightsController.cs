using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public sealed class FlightsController(AirlineDb db, FlightOperations operations) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? date, string? q = null, FlightStatus? status = null, int p = 1)
    {
        var search = q?.Trim();
        var query = db.WithSchedule().AsNoTracking();
        if (date.HasValue)
            query = query.Where(f => f.Date == date);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(f => f.Route.Number.Contains(search) || f.Aircraft.Registration.Contains(search));
        if (status.HasValue)
            query = query.Where(f => f.Status == status);

        var results = await query.OrderByDescending(f => f.DepartureUtc).ThenBy(f => f.Id).ReadPageAsync(p);
        return View(new FlightsPage(results, search, date, status));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var flight = await db.WithSchedule().AsNoTracking().Include(f => f.Crew).ThenInclude(c => c.Employee)
            .SingleOrDefaultAsync(f => f.Id == id);
        if (flight is null)
            return NotFound();

        var memberIds = flight.Crew.Select(c => c.EmployeeId).ToArray();
        var employees = await db.Employees.Where(e => !memberIds.Contains(e.Id)).OrderBy(e => e.Name)
            .Select(e => new SelectListItem(e.Name + " · " + e.Position, e.Id.ToString())).ToListAsync();
        var tickets = await db.Tickets.AsNoTracking().Where(t => t.FlightId == id)
            .OrderBy(t => t.Status == PaymentStatus.Cancelled).ThenBy(t => t.Id).ToListAsync();
        var seats = Rules.SeatMap(flight.Aircraft,
            tickets.Where(t => t.Status != PaymentStatus.Cancelled).Select(t => t.Seat).ToHashSet());
        return View(new FlightDetail(flight, seats, tickets, employees));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (id == 0)
            return await RenderAsync(new FlightForm(), 0);

        var flight = await db.WithSchedule().AsNoTracking().SingleOrDefaultAsync(f => f.Id == id);
        if (flight is null)
            return NotFound();

        return await RenderAsync(new FlightForm
        {
            RouteId = flight.RouteId,
            Date = flight.Date,
            AircraftId = flight.AircraftId,
            Status = flight.Status,
            ActualDeparture = Local(flight.ActualDepartureUtc, flight.Route.Origin),
            ActualArrival = Local(flight.ActualArrivalUtc, flight.Route.Destination)
        }, id);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, FlightForm form)
    {
        if (form.Date.Year is < 1900 or > 2199)
            ModelState.AddModelError(nameof(form.Date), "Выберите дату в диапазоне 1900–2199.");
        if (ModelState.IsValid)
        {
            try
            {
                var flight = await operations.SaveAsync(form, id);
                TempData["Notice"] = "Перелёт сохранён.";
                return RedirectToAction(nameof(Details), new { flight.Id });
            }
            catch (RuleException error) { ModelState.AddModelError("", error.Message); }
            catch (DbUpdateException error) when (error.IsConstraintViolation())
            { ModelState.AddModelError("", "На эту дату уже создан перелёт с таким номером рейса."); }
        }

        return await RenderAsync(form, id);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var flight = await db.Flights.FindAsync(id);
        if (flight is null)
            return NotFound();

        db.Remove(flight);
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = "Перелёт удалён.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException error) when (error.IsConstraintViolation())
        {
            TempData["Error"] = "Удаление недоступно, пока существуют билеты на перелёт.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Assign(int id, int employeeId)
    {
        try
        {
            await operations.AssignAsync(id, employeeId);
            TempData["Notice"] = "Сотрудник назначен.";
        }
        catch (RuleException error) { TempData["Error"] = error.Message; }

        return RedirectToAction(nameof(Details), "Flights", new { id }, "crew");
    }

    [HttpPost]
    public async Task<IActionResult> RemoveMember(int id, int employeeId)
    {
        await db.CrewAssignments.Where(c => c.FlightId == id && c.EmployeeId == employeeId).ExecuteDeleteAsync();
        TempData["Notice"] = "Назначение снято.";
        return RedirectToAction(nameof(Details), "Flights", new { id }, "crew");
    }

    private async Task<IActionResult> RenderAsync(FlightForm form, int id)
    {
        ViewBag.Id = id;
        ViewBag.Routes = await db.Routes.OrderBy(r => r.Number)
            .Select(r => new SelectListItem(r.Number + " · " + r.Origin.Code + " → " + r.Destination.Code,
                r.Id.ToString())).ToListAsync();
        ViewBag.Aircraft = await db.Aircraft.OrderBy(a => a.Registration)
            .Select(a => new SelectListItem(a.Registration + " · " + a.Model.Name, a.Id.ToString())).ToListAsync();
        return View(form);
    }

    private static DateTime? Local(DateTime? time, Airport airport)
        => time is null ? null : Rules.Local(time.Value, airport.TimeZoneId);
}
