using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Aircraft
{
    public int Id { get; set; }

    public string Registration { get; set; } = null!;

    public int ModelId { get; set; }

    public int RangeKm { get; set; }

    public int BusinessSeats { get; set; }

    public int EconomySeats { get; set; }

    public int Status { get; set; }

    public DateOnly LastMaintenance { get; set; }

    public virtual ICollection<Flight> Flights { get; set; } = new List<Flight>();

    public virtual AircraftModel Model { get; set; } = null!;
}
