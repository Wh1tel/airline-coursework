using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Airline.Web.Services;
using Airline.Web.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Airline.Web.Models;

public static class Ui
{
    public static string Label(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();
}

public sealed record BoardRow(Flight Flight, bool Arrival, DateTime Planned, DateTime? Actual)
{
    public string OtherAirport => Arrival ? Flight.Route.Origin.Code : Flight.Route.Destination.Code;
    public string OtherCity => Arrival ? Flight.Route.Origin.City : Flight.Route.Destination.City;
}

public sealed record BoardPage(IReadOnlyList<Airport> Airports, Airport? Airport, DateOnly Date,
    string Direction, IReadOnlyList<BoardRow> Rows);

public sealed record FlightDetail(Flight Flight, IReadOnlyList<Seat> Seats, IReadOnlyList<Ticket> Tickets,
    IReadOnlyList<SelectListItem> EmployeeOptions);

public sealed record CatalogField(PropertyInfo Property, string Label, IReadOnlyList<SelectListItem>? Options)
{
    public string Name => Property.Name;
}

public sealed record CatalogPage(string Title, IReadOnlyList<CatalogField> Fields, PagedResult<IEntity> Results, string? Search);

public sealed record FlightsPage(PagedResult<Flight> Results, string? Search, DateOnly? Date, FlightStatus? Status);

public sealed record Pager(PageInfo Page, string? Search, DateOnly? Date = null, FlightStatus? Status = null)
{
    public Dictionary<string, string> RouteValues(int destination)
    {
        var values = new Dictionary<string, string> { ["p"] = destination.ToString() };
        if (!string.IsNullOrEmpty(Search)) values["q"] = Search;
        if (Date is { } day) values["date"] = day.ToString("yyyy-MM-dd");
        if (Status is { } state) values["status"] = state.ToString();
        return values;
    }
}

public sealed record CatalogEdit(string Title, IReadOnlyList<CatalogField> Fields, IEntity Item);
