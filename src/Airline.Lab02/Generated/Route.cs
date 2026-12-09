using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Route
{
    public int Id { get; set; }

    public string Number { get; set; } = null!;

    public int OriginId { get; set; }

    public int DestinationId { get; set; }

    public TimeOnly Departure { get; set; }

    public TimeOnly Arrival { get; set; }

    public int ArrivalDayOffset { get; set; }

    public int BasePrice { get; set; }

    public virtual Airport Destination { get; set; } = null!;

    public virtual ICollection<Flight> Flights { get; set; } = new List<Flight>();

    public virtual Airport Origin { get; set; } = null!;
}
