using Airline.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Controllers;

public sealed record DirectoryRow(string Code, string Detail, string Extra);
public sealed record DirectoryPage(string Title, string DetailHeader, string ExtraHeader, PagedResult<DirectoryRow> Data);

public abstract class ReadDirectoryController : Controller
{
    protected async Task<IActionResult> PageAsync<T>(string title, string detail, string extra,
        IOrderedQueryable<T> query, Func<T, DirectoryRow> toRow, int p)
    {
        Response.Headers["X-Generated-Utc"] = DateTime.UtcNow.ToString("O");
        var data = await query.ReadPageAsync(p);
        return View("~/Views/Lab04/Index.cshtml", new DirectoryPage(title, detail, extra, data.Convert(toRow)));
    }
}

public sealed class LabAirportsController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Аэропорты", "Название", "Город", db.Airports.AsNoTracking().OrderBy(a => a.Code),
            a => new DirectoryRow(a.Code, a.Name, a.City), p);
}

public sealed class LabAircraftController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Самолёты", "Модель", "Дальность, км", db.Aircraft.AsNoTracking()
            .Include(a => a.Model).OrderBy(a => a.Registration),
            a => new DirectoryRow(a.Registration, a.Model.Name, a.RangeKm.ToString()), p);
}

public sealed class LabRoutesController(AirlineDb db) : ReadDirectoryController
{
    [HttpGet, ResponseCache(CacheProfileName = "Lab04", VaryByQueryKeys = ["p"])]
    public Task<IActionResult> Index(int p = 1) =>
        PageAsync("Рейсы", "Аэропорт вылета", "Аэропорт прилёта", db.Routes.AsNoTracking()
            .Include(r => r.Origin).Include(r => r.Destination).OrderBy(r => r.Number),
            r => new DirectoryRow(r.Number, r.Origin.Code + " · " + r.Origin.Name,
                r.Destination.Code + " · " + r.Destination.Name), p);
}
