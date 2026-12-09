using System;
using System.Collections.Generic;

namespace Airline.Lab02.Generated;

public partial class Airport
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string City { get; set; } = null!;

    public string Country { get; set; } = null!;

    public string TimeZoneId { get; set; } = null!;

    public virtual ICollection<Route> RouteDestinations { get; set; } = new List<Route>();

    public virtual ICollection<Route> RouteOrigins { get; set; } = new List<Route>();
}
