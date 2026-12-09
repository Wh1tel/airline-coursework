using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Flight
{
    public int Id { get; set; }

    public int RouteId { get; set; }

    public DateOnly Date { get; set; }

    public int AircraftId { get; set; }

    public int Status { get; set; }

    public DateTime DepartureUtc { get; set; }

    public DateTime ArrivalUtc { get; set; }

    public DateTime? ActualDepartureUtc { get; set; }

    public DateTime? ActualArrivalUtc { get; set; }

    public virtual Aircraft Aircraft { get; set; } = null!;

    public virtual Route Route { get; set; } = null!;

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
