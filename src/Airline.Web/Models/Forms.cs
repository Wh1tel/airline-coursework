using System.ComponentModel.DataAnnotations;

namespace Airline.Web.Models;

public sealed class FlightForm
{
    [Display(Name = "Рейс"), Range(1, int.MaxValue)]
    public int RouteId { get; set; }
    [Display(Name = "Дата вылета"), DataType(DataType.Date)]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Display(Name = "Самолёт"), Range(1, int.MaxValue)]
    public int AircraftId { get; set; }
    [Display(Name = "Статус"), EnumDataType(typeof(FlightStatus))]
    public FlightStatus Status { get; set; }
    [Display(Name = "Фактический вылет (местное время аэропорта вылета)")]
    public DateTime? ActualDeparture { get; set; }
    [Display(Name = "Фактический прилёт (местное время аэропорта прилёта)")]
    public DateTime? ActualArrival { get; set; }
}

public sealed class TicketForm
{
    [Display(Name = "ФИО пассажира"), Required, StringLength(120)]
    public string Passenger { get; set; } = "";
    [Display(Name = "Серия и номер паспорта"), Required, StringLength(24), RegularExpression(@"[\p{L}\p{Nd}][\p{L}\p{Nd} -]{3,23}")]
    public string Passport { get; set; } = "";
    [Display(Name = "Место"), Required, StringLength(8)]
    public string Seat { get; set; } = "";
    [Display(Name = "Оплата"), EnumDataType(typeof(PaymentStatus))]
    public PaymentStatus Status { get; set; }
    [Display(Name = "Багаж")]
    public bool Baggage { get; set; }
    [Display(Name = "Питание")]
    public bool Meal { get; set; }
}
