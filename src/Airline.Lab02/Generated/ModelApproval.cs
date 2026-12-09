using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class ModelApproval
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public int ModelId { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual AircraftModel Model { get; set; } = null!;
}
