using System.Text.Json;
using Airline.Web.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Airline.Lab03;

public sealed record TableSnapshot(DateTime CreatedUtc, JsonElement Rows);

public sealed class TableCache(IServiceScopeFactory scopeFactory, IMemoryCache cache)
{
    public static IReadOnlyList<string> Names { get; } =
        ["Airports", "AircraftModels", "Aircraft", "Employees", "Routes", "Flights", "Tickets", "CrewAssignments", "ModelApprovals"];
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(2 * 24 + 240);

    public async Task<TableSnapshot> GetAsync(string name)
    {
        var key = name.ToLowerInvariant();
        if (cache.TryGetValue<TableSnapshot>(key, out var saved) && saved is not null)
            return saved;

        await _refresh.WaitAsync();
        try
        {
            if (cache.TryGetValue<TableSnapshot>(key, out saved) && saved is not null)
                return saved;

            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AirlineDb>();
            var rows = key switch
            {
                "airports" => await SnapshotAsync(db.Airports.OrderBy(a => a.Id)),
                "aircraftmodels" => await SnapshotAsync(db.AircraftModels.OrderBy(m => m.Id)),
                "aircraft" => await SnapshotAsync(db.Aircraft.OrderBy(a => a.Id)
                    .Select(a => new { a.Registration, Model = a.Model.Name, a.RangeKm, a.BusinessSeats, a.EconomySeats, a.Status })),
                "employees" => await SnapshotAsync(db.Employees.OrderBy(e => e.Id)),
                "routes" => await SnapshotAsync(db.Routes.OrderBy(r => r.Id)
                    .Select(r => new { r.Number, Origin = r.Origin.Code, Destination = r.Destination.Code, r.Departure, r.Arrival, r.BasePrice })),
                "flights" => await SnapshotAsync(db.Flights.OrderBy(f => f.Id)
                    .Select(f => new { f.Id, f.Route.Number, f.Aircraft.Registration, f.Date, f.Status })),
                "tickets" => await SnapshotAsync(db.Tickets.OrderBy(t => t.Id)
                    .Select(t => new { t.Number, t.FlightId, t.Seat, t.Price, t.Status })),
                "crewassignments" => await SnapshotAsync(db.CrewAssignments.OrderBy(c => c.FlightId).ThenBy(c => c.EmployeeId)
                    .Select(c => new { c.FlightId, Employee = c.Employee.Name, c.Employee.Position })),
                "modelapprovals" => await SnapshotAsync(db.ModelApprovals.OrderBy(a => a.Id)
                    .Select(a => new { Employee = a.Employee.Name, Model = a.Model.Name })),
                _ => throw new ArgumentOutOfRangeException(nameof(name))
            };
            var snapshot = new TableSnapshot(DateTime.UtcNow, rows);
            return cache.Set(key, snapshot, Lifetime);
        }
        finally
        {
            _refresh.Release();
        }
    }

    private static async Task<JsonElement> SnapshotAsync<T>(IQueryable<T> query) where T : class
        => JsonSerializer.SerializeToElement(await query.AsNoTracking().Take(20).ToListAsync());
}
