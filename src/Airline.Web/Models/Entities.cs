using System.ComponentModel.DataAnnotations;

namespace Airline.Web.Models;

public interface IEntity
{
    int Id { get; set; }
}

public enum AircraftStatus
{
    [Display(Name = "В строю")] Active,
    [Display(Name = "На техобслуживании")] Maintenance,
    [Display(Name = "Выведен из эксплуатации")] Retired
}

public enum FlightStatus
{
    [Display(Name = "По расписанию")] Scheduled,
    [Display(Name = "Задерживается")] Delayed,
    [Display(Name = "Посадка")] Boarding,
    [Display(Name = "Вылетел")] Departed,
    [Display(Name = "Прибыл")] Arrived,
    [Display(Name = "Отменён")] Cancelled
}

public enum PaymentStatus
{
    [Display(Name = "Ожидает оплаты")] Pending,
    [Display(Name = "Оплачен")] Paid,
    [Display(Name = "Аннулирован")] Cancelled
}

public enum CabinClass
{
    [Display(Name = "Бизнес")] Business,
    [Display(Name = "Эконом")] Economy
}

public sealed class Airport : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Код IATA"), Required, StringLength(3), RegularExpression("[A-Za-z]{3}", ErrorMessage = "Введите три латинские буквы.")]
    public string Code { get; set; } = "";
    [Display(Name = "Название"), Required, StringLength(120)]
    public string Name { get; set; } = "";
    [Display(Name = "Город"), Required, StringLength(80)]
    public string City { get; set; } = "";
    [Display(Name = "Страна"), Required, StringLength(80)]
    public string Country { get; set; } = "";
    [Display(Name = "Часовой пояс (IANA)"), Required, StringLength(80)]
    public string TimeZoneId { get; set; } = "Europe/Moscow";
}

public sealed class AircraftModel : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Модель"), Required, StringLength(80)]
    public string Name { get; set; } = "";
}

public sealed class Aircraft : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Бортовой номер"), Required, StringLength(20)]
    public string Registration { get; set; } = "";
    [Display(Name = "Модель"), Range(1, int.MaxValue)]
    public int ModelId { get; set; }
    public AircraftModel Model { get; set; } = null!;
    [Display(Name = "Дальность, км"), Range(1, 30000)]
    public int RangeKm { get; set; }
    [Display(Name = "Мест в бизнес-классе"), Range(0, 100)]
    public int BusinessSeats { get; set; }
    [Display(Name = "Мест в экономклассе"), Range(0, 600)]
    public int EconomySeats { get; set; }
    [Display(Name = "Статус")]
    public AircraftStatus Status { get; set; }
    [Display(Name = "Последнее ТО"), DataType(DataType.Date)]
    public DateOnly LastMaintenance { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}

public sealed class Route : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Номер рейса"), Required, StringLength(16)]
    public string Number { get; set; } = "";
    [Display(Name = "Аэропорт вылета"), Range(1, int.MaxValue)]
    public int OriginId { get; set; }
    public Airport Origin { get; set; } = null!;
    [Display(Name = "Аэропорт прилёта"), Range(1, int.MaxValue)]
    public int DestinationId { get; set; }
    public Airport Destination { get; set; } = null!;
    [Display(Name = "Время вылета")]
    public TimeOnly Departure { get; set; }
    [Display(Name = "Время прилёта")]
    public TimeOnly Arrival { get; set; }
    [Display(Name = "Смещение даты прилёта, дней"), Range(-1, 2)]
    public int ArrivalDayOffset { get; set; }
    [Display(Name = "Базовая стоимость, ₽"), Range(1, 10000000)]
    public int BasePrice { get; set; }
}

public sealed class Employee : IEntity
{
    public int Id { get; set; }
    [Display(Name = "ФИО"), Required, StringLength(120)]
    public string Name { get; set; } = "";
    [Display(Name = "Должность"), Required, StringLength(80)]
    public string Position { get; set; } = "";
    [Display(Name = "Квалификация"), Required, StringLength(120)]
    public string Qualification { get; set; } = "";
    [Display(Name = "Медосмотр действителен по"), DataType(DataType.Date)]
    public DateOnly MedicalValidThrough { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Display(Name = "Общий налёт, ч"), Range(0, 100000)]
    public int FlightHours { get; set; }
}

public sealed class ModelApproval : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Сотрудник"), Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    [Display(Name = "Допущенная модель"), Range(1, int.MaxValue)]
    public int ModelId { get; set; }
    public AircraftModel Model { get; set; } = null!;
}

public sealed class Flight : IEntity
{
    public int Id { get; set; }
    [Display(Name = "Рейс"), Range(1, int.MaxValue)]
    public int RouteId { get; set; }
    public Route Route { get; set; } = null!;
    [Display(Name = "Дата вылета"), DataType(DataType.Date)]
    public DateOnly Date { get; set; }
    [Display(Name = "Самолёт"), Range(1, int.MaxValue)]
    public int AircraftId { get; set; }
    public Aircraft Aircraft { get; set; } = null!;
    [Display(Name = "Статус")]
    public FlightStatus Status { get; set; }
    public DateTime DepartureUtc { get; set; }
    public DateTime ArrivalUtc { get; set; }
    public DateTime? ActualDepartureUtc { get; set; }
    public DateTime? ActualArrivalUtc { get; set; }
    public ICollection<CrewAssignment> Crew { get; set; } = [];
}

public sealed class CrewAssignment
{
    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}

public sealed class Ticket : IEntity
{
    public int Id { get; set; }
    [StringLength(24)]
    public string Number { get; set; } = "";
    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;
    [StringLength(120)]
    public string Passenger { get; set; } = "";
    [StringLength(24)]
    public string Passport { get; set; } = "";
    public CabinClass CabinClass { get; set; }
    [StringLength(8)]
    public string Seat { get; set; } = "";
    public int Price { get; set; }
    public PaymentStatus Status { get; set; }
    public bool Baggage { get; set; }
    public bool Meal { get; set; }
}
