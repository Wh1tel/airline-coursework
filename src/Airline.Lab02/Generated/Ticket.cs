using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Ticket
{
    public int Id { get; set; }

    public string Number { get; set; } = null!;

    public int FlightId { get; set; }

    public string Passenger { get; set; } = null!;

    public string Passport { get; set; } = null!;

    public int CabinClass { get; set; }

    public string Seat { get; set; } = null!;

    public int Price { get; set; }

    public string Status { get; set; } = null!;

    public bool Baggage { get; set; }

    public bool Meal { get; set; }

    public virtual Flight Flight { get; set; } = null!;
}
