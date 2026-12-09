using Airline.Web.Data;
using Airline.Web.Labs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public sealed record DirectoryRow(string Code, string Detail, string Extra);
public sealed record DirectoryPage(string Title, string DetailHeader, string ExtraHeader, PagedResult<DirectoryRow> Data);

public abstract class ReadDirectoryController : Controller
{
    protected async Task<IActionResult> PageAsync(string title, string detail, string extra,
        IOrderedQueryable<DirectoryRow> query, int p)
    {
        Response.Headers["X-Generated-Utc"] = DateTime.UtcNow.ToString("O");
        return View("~/Views/Lab04/Index.cshtml", new DirectoryPage(title, detail, extra, await query.ReadPageAsync(p)));
    }
}

public sealed class LabAirportsController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Аэропорты", "Название", "Город", db.Airports.AsNoTracking().OrderBy(a => a.Code)
            .Select(a => new DirectoryRow(a.Code, a.Name, a.City)).OrderBy(a => a.Code), p);
}

public sealed class LabAircraftController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Самолёты", "Модель", "Дальность, км", db.Aircraft.AsNoTracking()
            .Select(a => new DirectoryRow(a.Registration, a.Model.Name, a.RangeKm.ToString())).OrderBy(a => a.Code), p);
}

public sealed class LabRoutesController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Рейсы", "Аэропорт вылета", "Аэропорт прилёта", db.Routes.AsNoTracking()
            .Select(r => new DirectoryRow(r.Number, r.Origin.Code + " · " + r.Origin.Name,
                r.Destination.Code + " · " + r.Destination.Name)).OrderBy(r => r.Code), p);
}
