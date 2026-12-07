using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Airline.Web.Controllers;

public sealed class BoardController(BoardQuery board) : Controller
{
    public async Task<IActionResult> Index(int? airportId, DateOnly? date, string? direction)
    {
        if (date is { Year: < 1900 or > 2199 })
            return BadRequest("Выберите дату в диапазоне 1900–2199.");
        return View(await board.ReadAsync(airportId, date, direction));
    }
}
