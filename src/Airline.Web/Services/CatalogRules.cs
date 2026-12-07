using Route = Airline.Web.Models.Route;
using Airline.Web.Data;
using Airline.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Services;

public sealed class CatalogRules(AirlineDb db, TimeProvider clock)
{
    public async Task ValidateAsync(IEntity item)
    {
        switch (item)
        {
            case Airport airport:
                airport.Code = airport.Code.Trim().ToUpperInvariant();
                if (!TimeZoneInfo.TryConvertIanaIdToWindowsId(airport.TimeZoneId, out _) ||
                    !TimeZoneInfo.TryFindSystemTimeZoneById(airport.TimeZoneId, out _))
                    throw new RuleException("Укажите часовой пояс IANA, например Europe/Moscow.");
                if (airport.Id != 0 && db.Entry(airport).Property(a => a.TimeZoneId).OriginalValue != airport.TimeZoneId &&
                    await db.Flights.AnyAsync(f => f.Route.OriginId == airport.Id || f.Route.DestinationId == airport.Id))
                    throw new RuleException("Аэропорт используется в расписании. Изменение часового пояса недоступно.");
                break;
            case Route route:
                route.Number = route.Number.Trim().ToUpperInvariant();
                if (route.OriginId == route.DestinationId)
                    throw new RuleException("Укажите разные аэропорты вылета и прилёта.");
                if (route.Id != 0 &&
                    (db.Entry(route).Property(r => r.OriginId).OriginalValue != route.OriginId ||
                     db.Entry(route).Property(r => r.DestinationId).OriginalValue != route.DestinationId) &&
                    await db.Flights.AnyAsync(f => f.RouteId == route.Id))
                    throw new RuleException("Маршрут используется в расписании. Аэропорты изменить нельзя.");
                break;
            case AircraftModel model:
                model.Name = model.Name.Trim();
                break;
            case Aircraft aircraft:
                aircraft.Registration = aircraft.Registration.Trim().ToUpperInvariant();
                if (!Enum.IsDefined(aircraft.Status))
                    throw new RuleException("Выберите допустимый статус самолёта.");
                if (aircraft.BusinessSeats + aircraft.EconomySeats == 0)
                    throw new RuleException("Укажите хотя бы одно место в салоне.");
                if (aircraft.Id == 0)
                    break;
                var entry = db.Entry(aircraft);
                if ((entry.Property(a => a.ModelId).OriginalValue != aircraft.ModelId ||
                     entry.Property(a => a.BusinessSeats).OriginalValue != aircraft.BusinessSeats ||
                     entry.Property(a => a.EconomySeats).OriginalValue != aircraft.EconomySeats) &&
                    await db.Flights.AnyAsync(f => f.AircraftId == aircraft.Id))
                    throw new RuleException("Самолёт используется в расписании. Модель и схема мест закреплены за перелётами.");
                if (aircraft.Status != AircraftStatus.Active && await db.Flights.AnyAsync(f => f.AircraftId == aircraft.Id &&
                    (f.Status == FlightStatus.Scheduled || f.Status == FlightStatus.Boarding || f.Status == FlightStatus.Delayed)))
                    throw new RuleException("Перед изменением статуса переназначьте самолёт на готовящихся к вылету перелётах.");
                break;
            case Employee employee when employee.Id != 0:
                var assignments = await db.WithSchedule().AsNoTracking()
                    .Where(f => f.Status != FlightStatus.Cancelled &&
                        f.ArrivalUtc >= clock.GetUtcNow().UtcDateTime &&
                        f.Crew.Any(c => c.EmployeeId == employee.Id)).ToListAsync();
                if (assignments.Any(f => FlightOperations.DutyEnd(f) > employee.MedicalValidThrough))
                    throw new RuleException("Новый срок меддопуска не покрывает назначенные перелёты.");
                break;
            case ModelApproval approval when approval.Id != 0:
                var original = db.Entry(approval);
                var employeeId = original.Property(a => a.EmployeeId).OriginalValue;
                var modelId = original.Property(a => a.ModelId).OriginalValue;
                if (employeeId != approval.EmployeeId || modelId != approval.ModelId)
                    await ValidateApprovalRemovalAsync(employeeId, modelId);
                break;
        }
    }

    public async Task ValidateApprovalRemovalAsync(int employeeId, int modelId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (await db.CrewAssignments.AnyAsync(c => c.EmployeeId == employeeId &&
            c.Flight.Aircraft.ModelId == modelId && c.Flight.Status != FlightStatus.Cancelled &&
            c.Flight.ArrivalUtc >= now))
            throw new RuleException("Допуск необходим для назначенного перелёта.");
    }
}
