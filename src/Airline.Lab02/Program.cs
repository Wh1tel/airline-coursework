using System.Data;
using System.Text;
using Airline.Lab02.Generated;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;
var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json").AddEnvironmentVariables().Build();
var options = new DbContextOptionsBuilder<AirlineSqlContext>()
    .UseSqlServer(configuration.GetConnectionString("Airline")).Options;
await using var db = new AirlineSqlContext(options);

var airports = db.Airports.AsNoTracking();
var routes = db.Routes.AsNoTracking();
Print("1. Все аэропорты", await airports.OrderBy(a => a.Code)
    .Select(a => new { a.Code, a.Name, a.City, a.Country, a.TimeZoneId }).ToListAsync());
Print("2. Аэропорты Беларуси с кодом XA*", await airports.Where(a => a.Country == "Беларусь" && a.Code.StartsWith("XA"))
    .OrderBy(a => a.Code).Select(a => new { a.Code, a.City }).ToListAsync());
Print("3. Число рейсов и минимальная цена по аэропортам вылета", await routes.GroupBy(r => r.OriginId)
    .OrderBy(g => g.Key).Select(g => new { OriginId = g.Key, Count = g.Count(), MinPrice = g.Min(r => r.BasePrice) }).ToListAsync());

var paired = from route in routes
             join airport in airports on route.OriginId equals airport.Id
             select new { route.Number, OriginName = airport.Name, airport.Code, route.BasePrice };
Print("4. Номер рейса и название аэропорта вылета", await paired.OrderBy(p => p.Number)
    .Select(p => new { p.Number, p.OriginName }).Take(10).ToListAsync());
Print("5. Рейсы из XAA стоимостью от 4 300", await paired.Where(p => p.Code == "XAA" && p.BasePrice >= 4300)
    .OrderBy(p => p.Number).Select(p => new { p.Number, p.OriginName, p.BasePrice }).Take(10).ToListAsync());

if (args.Contains("--read-only"))
    return;

await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
var destination = await db.Airports.OrderBy(a => a.Id).FirstAsync();
var airportToAdd = new Airport
{
    Code = "QZY", Name = "Учебный аэропорт ЛР2", City = "Гомель",
    Country = "Беларусь", TimeZoneId = "Europe/Minsk"
};
db.Airports.Add(airportToAdd);
await db.SaveChangesAsync();
Console.WriteLine($"6. Вставлен аэропорт {airportToAdd.Code}, ID {airportToAdd.Id}");

var routeToAdd = new Route
{
    Number = "LAB24-DEMO", OriginId = airportToAdd.Id, DestinationId = destination.Id,
    Departure = new TimeOnly(10, 0), Arrival = new TimeOnly(12, 0), ArrivalDayOffset = 0, BasePrice = 4200
};
db.Routes.Add(routeToAdd);
await db.SaveChangesAsync();
Console.WriteLine($"7. Вставлен рейс {routeToAdd.Number}, ID {routeToAdd.Id}");

var updated = await db.Routes.Where(r => r.Id == routeToAdd.Id && r.BasePrice < 4500)
    .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.BasePrice, 4500));
var newPrice = await db.Routes.Where(r => r.Id == routeToAdd.Id).Select(r => r.BasePrice).SingleAsync();
Console.WriteLine($"8. Обновлено рейсов: {updated}, новая цена {newPrice}");

db.Routes.Remove(routeToAdd);
await db.SaveChangesAsync();
Console.WriteLine($"9. Удалён рейс {routeToAdd.Number}");
db.Airports.Remove(airportToAdd);
await db.SaveChangesAsync();
Console.WriteLine($"10. Удалён аэропорт {airportToAdd.Code}");
await transaction.RollbackAsync();
Console.WriteLine("Демонстрационная транзакция отменена. Исходные записи сохранены.");

static void Print<T>(string title, IReadOnlyList<T> rows)
{
    Console.WriteLine($"\n{title} ({rows.Count})");
    foreach (var row in rows)
        Console.WriteLine(row);
}
