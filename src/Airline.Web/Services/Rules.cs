using Airline.Web.Models;

namespace Airline.Web.Services;

public sealed class RuleException(string message) : Exception(message);

public sealed record Seat(string Code, int Row, CabinClass Class, bool Occupied);

public static class Rules
{
    public const int BaggagePrice = 1500;
    public const int MealPrice = 600;

    public static bool Overlaps(DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd)
        => start < otherEnd && otherStart < end;

    public static DateTime ToUtc(DateOnly date, TimeOnly time, string zoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var local = date.ToDateTime(time);
        if (zone.IsInvalidTime(local))
            throw new RuleException("Указанное время пропущено при переводе часов. Выберите другое время.");
        if (zone.IsAmbiguousTime(local))
            throw new RuleException("Указанное время повторяется при переводе часов. Выберите другое время.");
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    public static DateTime Local(DateTime utc, string zoneId)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc),
            TimeZoneInfo.FindSystemTimeZoneById(zoneId));

    public static DateTime DayStartUtc(DateOnly day, string zoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var local = day.ToDateTime(TimeOnly.MinValue);
        while (zone.IsInvalidTime(local))
            local = local.AddMinutes(1);
        return zone.IsAmbiguousTime(local)
            ? new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).UtcDateTime
            : TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    public static bool IsBookable(FlightStatus status)
        => status is FlightStatus.Scheduled or FlightStatus.Delayed or FlightStatus.Boarding;

    public static IReadOnlyList<Seat> SeatMap(Aircraft aircraft, IReadOnlySet<string> occupied)
    {
        var seats = new List<Seat>();
        AddCabin(aircraft.BusinessSeats, 1, "ACDF", CabinClass.Business);
        AddCabin(aircraft.EconomySeats, 1 + (aircraft.BusinessSeats + 3) / 4, "ABCDEF", CabinClass.Economy);
        return seats;

        void AddCabin(int capacity, int firstRow, string letters, CabinClass cabin)
        {
            for (var i = 0; i < capacity; i++)
            {
                var row = firstRow + i / letters.Length;
                var code = $"{row}{letters[i % letters.Length]}";
                seats.Add(new Seat(code, row, cabin, occupied.Contains(code)));
            }
        }
    }

    public static int Price(int basePrice, CabinClass cabin, bool baggage, bool meal)
        => basePrice * (cabin == CabinClass.Business ? 2 : 1)
           + (baggage ? BaggagePrice : 0) + (meal ? MealPrice : 0);

    public static void ValidateCrewMember(Employee employee, DateOnly dutyEnd, bool approved, bool overlaps)
    {
        if (employee.MedicalValidThrough < dutyEnd)
            throw new RuleException($"{employee.Name} — меддопуск истекает до окончания перелёта.");
        if (!approved)
            throw new RuleException($"{employee.Name} — нет допуска к модели самолёта.");
        if (overlaps)
            throw new RuleException($"{employee.Name} — уже назначен на пересекающийся перелёт.");
    }
}
