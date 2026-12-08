using Airline.Web.Controllers;
using Airline.Web.Data;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Tests;

public sealed class ControllerTests
{
    [Fact]
    public async Task DirectorySearchAndPagingKeepTheSameFilter()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await using var db = new AirlineDb(new DbContextOptionsBuilder<AirlineDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Airports.AddRange(Enumerable.Range(1, 31).Select(i => new Airport
        {
            Code = $"X{(char)('A' + i / 26)}{(char)('A' + i % 26)}", Name = $"Учебный {i:D2}",
            City = "Минск", Country = "Беларусь"
        }));
        await db.SaveChangesAsync();

        var controller = new AirportsController(db, new CatalogRules(db, TimeProvider.System));
        var view = Assert.IsType<ViewResult>(await controller.Index(" Учебный ", 2));
        var model = Assert.IsType<CatalogPage>(view.Model);
        Assert.Equal("Учебный", model.Search);
        Assert.Equal(new PageInfo(2, 2, 31), model.Results.Page);
        Assert.Equal(6, model.Results.Items.Count);
        Assert.Equal("Учебный 26", Assert.IsType<Airport>(model.Results.Items[0]).Name);
    }

    [Fact]
    public async Task FlightListCombinesNumberDateAndStatus()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await using var db = new AirlineDb(new DbContextOptionsBuilder<AirlineDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var clock = new FixedClock();
        await DemoData.InsertAsync(db, clock);
        var controller = new FlightsController(db, new FlightOperations(db));

        var view = Assert.IsType<ViewResult>(await controller.Index(new DateOnly(2026, 12, 7), "306", FlightStatus.Boarding));
        var model = Assert.IsType<FlightsPage>(view.Model);
        Assert.Equal("AV 306", Assert.Single(model.Results.Items).Route.Number);
        Assert.Equal("Boarding", new Pager(model.Results.Page, model.Search, model.Date, model.Status).RouteValues(2)["status"]);
    }

    [Fact]
    public void SqlServerSchemaUsesBoundedTextAndFilteredUniqueSeats()
    {
        using var db = new AirlineDb(new DbContextOptionsBuilder<AirlineDb>()
            .UseSqlServer("Server=localhost;Database=AirlineTest;Integrated Security=True").Options);
        var ddl = db.Database.GenerateCreateScript();
        Assert.Contains("[Seat] nvarchar(8) NOT NULL", ddl);
        Assert.Contains("[Status] nvarchar(12) NOT NULL", ddl);
        Assert.Contains("CREATE UNIQUE INDEX [IX_Tickets_FlightId_Seat]", ddl);
        Assert.Contains("WHERE [Status] <> 'Cancelled'", ddl);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
    }
}
