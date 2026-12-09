using Route = Airline.Web.Models.Route;
using Airline.Web.Models;
using Airline.Web.Services;

namespace Airline.Web.Data;

public static class BulkDemoData
{
    public const int DirectorySize = 100;
    public const int DetailSize = 10_000;

    public static async Task InsertAsync(AirlineDb db, TimeProvider clock, int directorySize = DirectorySize, int detailSize = DetailSize)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var airports = new Airport[directorySize];
        var models = new AircraftModel[directorySize];
        var staff = new Employee[directorySize];
        for (var i = 0; i < directorySize; i++)
        {
            var code = $"X{(char)('A' + i / 26)}{(char)('A' + i % 26)}";
            airports[i] = new Airport { Code = code, Name = $"Учебный аэропорт {i + 1:D3}",
                City = $"Учебный город {i + 1:D3}", Country = "Беларусь", TimeZoneId = "Europe/Minsk" };
            models[i] = new AircraftModel { Name = $"Учебная модель {i + 1:D3}" };
            staff[i] = new Employee { Name = $"Учебный сотрудник {i + 1:D3}", Position = "Пилот",
                Qualification = "Учебный допуск", FlightHours = 200 + i, MedicalValidThrough = today.AddYears(1) };
        }
        db.AddRange(airports);
        db.AddRange(models);
        db.AddRange(staff);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        for (var offset = 0; offset < detailSize; offset += directorySize)
        {
            var day = today.AddDays(-1 - offset / directorySize);
            var departure = Rules.ToUtc(day, new TimeOnly(10, 0), "Europe/Minsk");
            for (var i = 0; i < Math.Min(directorySize, detailSize - offset); i++)
            {
                var serial = offset + i + 1;
                var route = new Route { Number = $"TX{serial:D5}", OriginId = airports[i].Id,
                    DestinationId = airports[(i + 1) % directorySize].Id, Departure = new TimeOnly(10, 0),
                    Arrival = new TimeOnly(12, 0), BasePrice = 4000 };
                var aircraft = new Aircraft { Registration = $"SIM-{serial:D5}", ModelId = models[i].Id,
                    RangeKm = 5000, EconomySeats = 48, BusinessSeats = 8, LastMaintenance = day.AddDays(-7) };
                var flight = new Flight { Route = route, Aircraft = aircraft, Date = day, Status = FlightStatus.Arrived,
                    DepartureUtc = departure, ArrivalUtc = departure.AddHours(2),
                    ActualDepartureUtc = departure, ActualArrivalUtc = departure.AddHours(2) };
                db.Tickets.Add(new Ticket { Flight = flight, Number = $"TX-T-{serial:D5}",
                    Passenger = $"Учебный пассажир {serial:D5}", Passport = $"TEST-{serial:D7}", Seat = "3A",
                    CabinClass = CabinClass.Economy, Price = route.BasePrice, Status = PaymentStatus.Paid });
                db.CrewAssignments.Add(new CrewAssignment { Flight = flight, EmployeeId = staff[i].Id });
                db.ModelApprovals.Add(new ModelApproval { EmployeeId = staff[i].Id,
                    ModelId = models[(i + offset / directorySize) % directorySize].Id });
            }
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
        }
    }
}
