using Route = Airline.Web.Models.Route;
using Airline.Web.Models;
using Airline.Web.Services;

namespace Airline.Web.Data;

public static class DemoData
{
    public static async Task InsertAsync(AirlineDb db, TimeProvider clock)
    {
        var day = DateOnly.FromDateTime(Rules.Local(clock.GetUtcNow().UtcDateTime, "Europe/Moscow"));
        var svo = new Airport { Code = "SVO", Name = "Шереметьево", City = "Москва", Country = "Россия" };
        var led = new Airport { Code = "LED", Name = "Пулково", City = "Санкт-Петербург", Country = "Россия" };
        var aev = new Airport { Code = "AER", Name = "Сочи", City = "Сочи", Country = "Россия" };
        var svx = new Airport { Code = "SVX", Name = "Кольцово", City = "Екатеринбург", Country = "Россия", TimeZoneId = "Asia/Yekaterinburg" };
        var airbus = new AircraftModel { Name = "Airbus A320" };
        var boeing = new AircraftModel { Name = "Boeing 737-800" };
        var tails = new[] { "RA-73021", "RA-73108", "RA-73044", "RA-73215" };
        var aircraft = tails.Select((tail, index) => new Aircraft
        {
            Registration = tail, Model = index == 2 ? boeing : airbus, RangeKm = index == 2 ? 5400 : 6100,
            BusinessSeats = 12, EconomySeats = 48, LastMaintenance = day.AddDays(-36 - index)
        }).ToArray();

        var pilot = Employee("Александр Ветров", "Командир", "КВС", 6800, day.AddYears(1));
        var copilot = Employee("Мария Лебедева", "Второй пилот", "Линейный пилот", 2450, day.AddMonths(8));
        var attendant = Employee("Анна Северова", "Бортпроводник", "Старший бортпроводник", 3700, day.AddMonths(5));
        var expired = Employee("Иван Орлов", "Второй пилот", "Линейный пилот", 1900, day.AddDays(-15));

        db.AddRange(svo, led, aev, svx);
        db.AddRange(aircraft);
        db.AddRange(pilot, copilot, attendant, expired);
        db.ModelApprovals.AddRange(Approval(pilot, airbus), Approval(pilot, boeing), Approval(copilot, airbus),
            Approval(attendant, airbus), Approval(attendant, boeing), Approval(expired, airbus));

        var flights = new[]
        {
            Instance(Schedule("AV 104", svo, led, 8, 35, 10, 5, 4600), aircraft[0], day, FlightStatus.Arrived, 4, 1),
            Instance(Schedule("AV 217", aev, svo, 8, 20, 11, 40, 6900), aircraft[1], day, FlightStatus.Delayed),
            Instance(Schedule("AV 306", svo, svx, 12, 15, 16, 40, 7200), aircraft[0], day, FlightStatus.Boarding),
            Instance(Schedule("AV 412", led, svo, 12, 10, 13, 45, 4900), aircraft[2], day, FlightStatus.Scheduled),
            Instance(Schedule("AV 518", svo, aev, 15, 25, 18, 30, 6700), aircraft[3], day, FlightStatus.Cancelled),
            Instance(Schedule("AV 629", svx, svo, 19, 40, 20, 15, 7350), aircraft[0], day, FlightStatus.Scheduled),
            Instance(Schedule("AV 725", svo, led, 21, 20, 22, 50, 5200), aircraft[1], day, FlightStatus.Scheduled)
        };

        db.Flights.AddRange(flights);
        db.Flights.Add(Instance(flights[2].Route, aircraft[0], day.AddDays(1), FlightStatus.Scheduled));
        db.Flights.Add(Instance(flights[3].Route, aircraft[2], day.AddDays(1), FlightStatus.Scheduled));
        db.CrewAssignments.AddRange(new CrewAssignment { Flight = flights[2], Employee = pilot },
            new CrewAssignment { Flight = flights[2], Employee = copilot },
            new CrewAssignment { Flight = flights[2], Employee = attendant });

        var occupied = new[] { "1A", "1C", "2D", "4A", "4F", "5B", "5E", "6A", "6C", "7D", "7F", "8A", "9C", "10B", "11F" };
        for (var i = 0; i < occupied.Length; i++)
        {
            var cabin = i < 3 ? CabinClass.Business : CabinClass.Economy;
            db.Tickets.Add(new Ticket
            {
                Flight = flights[2], Number = $"AV-DEMO-{i + 1:000}",
                Passenger = $"Тестовый пассажир {i + 1:00}", Passport = $"DEMO-{i + 1:000000}",
                CabinClass = cabin, Seat = occupied[i], Status = i % 4 == 0 ? PaymentStatus.Pending : PaymentStatus.Paid,
                Baggage = i % 2 == 0, Price = Rules.Price(flights[2].Route.BasePrice, cabin, i % 2 == 0, false)
            });
        }

        await db.SaveChangesAsync();
    }

    private static Employee Employee(string name, string position, string qualification, int hours, DateOnly medical) =>
        new() { Name = name, Position = position, Qualification = qualification, FlightHours = hours, MedicalValidThrough = medical };

    private static ModelApproval Approval(Employee employee, AircraftModel model) =>
        new() { Employee = employee, Model = model };

    private static Route Schedule(string number, Airport origin, Airport destination,
        int departureHour, int departureMinute, int arrivalHour, int arrivalMinute, int price) =>
        new()
        {
            Number = number, Origin = origin, Destination = destination,
            Departure = new TimeOnly(departureHour, departureMinute), Arrival = new TimeOnly(arrivalHour, arrivalMinute),
            BasePrice = price
        };

    private static Flight Instance(Route route, Aircraft aircraft, DateOnly day, FlightStatus status,
        int? departureDelay = null, int? arrivalDelay = null)
    {
        var departure = Rules.ToUtc(day, route.Departure, route.Origin.TimeZoneId);
        var arrival = Rules.ToUtc(day, route.Arrival, route.Destination.TimeZoneId);
        return new Flight
        {
            Route = route, Aircraft = aircraft, Date = day, Status = status, DepartureUtc = departure, ArrivalUtc = arrival,
            ActualDepartureUtc = departureDelay.HasValue ? departure.AddMinutes(departureDelay.Value) : null,
            ActualArrivalUtc = arrivalDelay.HasValue ? arrival.AddMinutes(arrivalDelay.Value) : null
        };
    }
}
