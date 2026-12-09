using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Employee
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Position { get; set; } = null!;

    public string Qualification { get; set; } = null!;

    public DateOnly MedicalValidThrough { get; set; }

    public int FlightHours { get; set; }

    public virtual ICollection<ModelApproval> ModelApprovals { get; set; } = new List<ModelApproval>();

    public virtual ICollection<Flight> Flights { get; set; } = new List<Flight>();
}
