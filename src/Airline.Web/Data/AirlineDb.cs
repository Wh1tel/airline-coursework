using System.Data;
using Microsoft.EntityFrameworkCore.Storage;
using Route = Airline.Web.Models.Route;
using Airline.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Data;

public sealed class AirlineDb(DbContextOptions<AirlineDb> options) : DbContext(options)
{
    public DbSet<Airport> Airports => Set<Airport>();
    public DbSet<AircraftModel> AircraftModels => Set<AircraftModel>();
    public DbSet<Aircraft> Aircraft => Set<Aircraft>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<ModelApproval> ModelApprovals => Set<ModelApproval>();
    public DbSet<Flight> Flights => Set<Flight>();
    public DbSet<CrewAssignment> CrewAssignments => Set<CrewAssignment>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Airport>().HasIndex(a => a.Code).IsUnique();
        model.Entity<AircraftModel>().HasIndex(a => a.Name).IsUnique();
        model.Entity<Aircraft>().HasIndex(a => a.Registration).IsUnique();
        model.Entity<Route>().HasIndex(r => r.Number).IsUnique();
        model.Entity<ModelApproval>().HasIndex(a => new { a.EmployeeId, a.ModelId }).IsUnique();
        model.Entity<Flight>().HasIndex(f => new { f.RouteId, f.Date }).IsUnique();
        model.Entity<Flight>().HasIndex(f => f.DepartureUtc);
        model.Entity<Flight>().HasIndex(f => f.ArrivalUtc);
        model.Entity<Flight>().HasIndex(f => new { f.AircraftId, f.DepartureUtc });
        model.Entity<CrewAssignment>().HasKey(c => new { c.FlightId, c.EmployeeId });
        model.Entity<Ticket>().HasIndex(t => t.Number).IsUnique();
        model.Entity<Ticket>().Property(t => t.Status).HasConversion<string>().HasMaxLength(12);
        model.Entity<Ticket>().HasIndex(t => new { t.FlightId, t.Seat })
            .IsUnique().HasFilter("[Status] <> 'Cancelled'");

        foreach (var relationship in model.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            relationship.DeleteBehavior = DeleteBehavior.Restrict;

        model.Entity<CrewAssignment>().HasOne(c => c.Flight).WithMany(f => f.Crew)
            .HasForeignKey(c => c.FlightId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<ModelApproval>().HasOne(a => a.Employee).WithMany()
            .HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.Cascade);
    }

    public Task<IDbContextTransaction> BeginWriteAsync() =>
        Database.BeginTransactionAsync(IsolationLevel.Serializable);

    public IQueryable<Flight> WithSchedule() => Flights.Include(f => f.Route).ThenInclude(r => r.Origin)
        .Include(f => f.Route).ThenInclude(r => r.Destination)
        .Include(f => f.Aircraft).ThenInclude(a => a.Model);
}
