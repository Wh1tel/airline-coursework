using Airline.Web.Controllers;
using Airline.Web.Data;
using Airline.Web.Labs;
using Airline.Web.Models;
using Airline.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Tests;

public sealed class LabControllerTests
{
    [Fact]
    public async Task ApiCreatesReadsUpdatesAndDeletesFlight()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AirlineDb>().UseSqlite(connection).Options;
        await using var db = new AirlineDb(options);
        await db.Database.EnsureCreatedAsync();
        await DemoData.InsertAsync(db, TimeProvider.System);

        var route = await db.Routes.OrderBy(r => r.Id).FirstAsync();
        var aircraft = await db.Aircraft.FirstAsync(a => a.Status == AircraftStatus.Active);
        var form = new FlightForm { RouteId = route.Id, AircraftId = aircraft.Id, Date = new DateOnly(2031, 12, 10) };
        var controller = new FlightsApiController(db, new FlightOperations(db));

        var created = Assert.IsType<CreatedAtActionResult>((await controller.Create(form)).Result);
        var flight = Assert.IsType<ApiFlight>(created.Value);
        Assert.Equal(route.Number, flight.Number);
        Assert.Equal(aircraft.Registration, flight.Registration);
        Assert.Equal(flight.Id, (await controller.Get(flight.Id)).Value!.Id);

        form.Status = FlightStatus.Boarding;
        var updated = Assert.IsType<OkObjectResult>((await controller.Update(flight.Id, form)).Result);
        Assert.Equal(FlightStatus.Boarding, Assert.IsType<ApiFlight>(updated.Value).Status);
        Assert.IsType<NoContentResult>(await controller.Delete(flight.Id));
        Assert.IsType<NotFoundResult>((await controller.Get(flight.Id)).Result);
    }

    [Fact]
    public async Task ApiRefusesToDeleteFlightWithTickets()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AirlineDb>().UseSqlite(connection).Options;
        await using var db = new AirlineDb(options);
        await db.Database.EnsureCreatedAsync();
        await DemoData.InsertAsync(db, TimeProvider.System);
        var withTicket = await db.Tickets.Select(t => t.FlightId).FirstAsync();

        var controller = new FlightsApiController(db, new FlightOperations(db));
        var error = Assert.IsType<ObjectResult>(await controller.Delete(withTicket));

        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public async Task LoginReturnsTheFormWhenValidationFails()
    {
        var controller = new AccountsController(null!);
        var input = new LoginForm { Email = "invalid" };
        controller.ModelState.AddModelError(nameof(input.Email), "invalid");

        var response = Assert.IsType<ViewResult>(await controller.Login(input));

        Assert.Same(input, response.Model);
    }

    [Fact]
    public async Task UserManagementRequiresAdminPolicyAndValidatesRoles()
    {
        var authorization = Assert.Single(typeof(UsersController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Equal("ManageUsers", Assert.IsType<AuthorizeAttribute>(authorization).Policy);

        var controller = new UsersController(null!, null!);
        var form = new UserForm { Email = "operator@example.test", Role = "Unknown" };
        var result = Assert.IsType<ViewResult>(await controller.Edit(null, form));
        Assert.Same(form, result.Model);
        Assert.False(controller.ModelState.IsValid);
    }
}
