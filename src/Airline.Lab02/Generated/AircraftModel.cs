using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class AircraftModel
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Aircraft> Aircraft { get; set; } = new List<Aircraft>();

    public virtual ICollection<ModelApproval> ModelApprovals { get; set; } = new List<ModelApproval>();
}
