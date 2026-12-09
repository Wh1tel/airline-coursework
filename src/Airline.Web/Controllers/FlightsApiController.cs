using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public sealed record ApiFlight(int Id, int RouteId, string Number, string Origin, string Destination, int AircraftId,
    string Registration, DateOnly Date, FlightStatus Status, DateTime? ActualDeparture, DateTime? ActualArrival);
public sealed record LookupItem(int Id, string Label);
public sealed record FlightLookups(IReadOnlyList<LookupItem> Routes, IReadOnlyList<LookupItem> Aircraft);

[ApiController, Route("api/flights"), IgnoreAntiforgeryToken, Produces("application/json")]
public sealed class FlightsApiController(AirlineDb db, FlightOperations operations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ApiFlight>>> List(string? q, int p = 1)
    {
        var query = db.WithSchedule().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim();
            query = query.Where(f => f.Route.Number.Contains(search) || f.Aircraft.Registration.Contains(search));
        }
        var result = await query.OrderByDescending(f => f.Date).ThenBy(f => f.Id).ReadPageAsync(p);
        return result.Convert(ToDto);
    }

    [HttpGet("{id:int:min(1)}")]
    [ProducesResponseType<ApiFlight>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiFlight>> Get(int id)
    {
        var flight = await db.WithSchedule().AsNoTracking().SingleOrDefaultAsync(f => f.Id == id);
        return flight is null ? NotFound() : ToDto(flight);
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<FlightLookups>> Lookups()
    {
        var routes = await db.Routes.OrderBy(r => r.Number)
            .Select(r => new LookupItem(r.Id, r.Number + " · " + r.Origin.Code + " → " + r.Destination.Code)).ToListAsync();
        var aircraft = await db.Aircraft.OrderBy(a => a.Registration)
            .Select(a => new LookupItem(a.Id, a.Registration + " · " + a.Model.Name)).ToListAsync();
        return new FlightLookups(routes, aircraft);
    }

    [HttpPost]
    [ProducesResponseType<ApiFlight>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiFlight>> Create(FlightForm form) => await SaveAsync(0, form);

    [HttpPut("{id:int:min(1)}")]
    [ProducesResponseType<ApiFlight>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiFlight>> Update(int id, FlightForm form)
    {
        if (!await db.Flights.AnyAsync(f => f.Id == id))
            return NotFound();
        return await SaveAsync(id, form);
    }

    [HttpDelete("{id:int:min(1)}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var removed = await db.Flights.Where(f => f.Id == id).ExecuteDeleteAsync();
            return removed == 0 ? NotFound() : NoContent();
        }
        catch (System.Data.Common.DbException error) when (error.IsConstraintViolation())
        {
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Удаление недоступно, пока существуют билеты на перелёт.");
        }
    }

    private async Task<ActionResult<ApiFlight>> SaveAsync(int id, FlightForm form)
    {
        if (form.Date.Year is < 1900 or > 2199)
        {
            ModelState.AddModelError(nameof(form.Date), "Выберите дату в диапазоне 1900–2199.");
            return ValidationProblem();
        }
        try
        {
            var flight = await operations.SaveAsync(form, id);
            var result = ToDto(flight);
            return id == 0 ? CreatedAtAction(nameof(Get), new { flight.Id }, result) : Ok(result);
        }
        catch (RuleException error)
        {
            if (id > 0 && !await db.Flights.AnyAsync(f => f.Id == id))
                return NotFound();
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: error.Message);
        }
        catch (DbUpdateException error) when (error.IsConstraintViolation())
        {
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "На эту дату уже создан перелёт с таким номером рейса.");
        }
    }

    private static ApiFlight ToDto(Flight f) => new(f.Id, f.RouteId, f.Route.Number, f.Route.Origin.Code,
        f.Route.Destination.Code, f.AircraftId, f.Aircraft.Registration, f.Date, f.Status,
        f.ActualDepartureUtc is { } departure ? Rules.Local(departure, f.Route.Origin.TimeZoneId) : null,
        f.ActualArrivalUtc is { } arrival ? Rules.Local(arrival, f.Route.Destination.TimeZoneId) : null);
}
