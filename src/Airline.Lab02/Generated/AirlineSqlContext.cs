using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Airline.Lab02.Generated;

public partial class AirlineSqlContext : DbContext
{
    public AirlineSqlContext(DbContextOptions<AirlineSqlContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Aircraft> Aircraft { get; set; }

    public virtual DbSet<AircraftModel> AircraftModels { get; set; }

    public virtual DbSet<Airport> Airports { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<Flight> Flights { get; set; }

    public virtual DbSet<ModelApproval> ModelApprovals { get; set; }

    public virtual DbSet<Route> Routes { get; set; }

    public virtual DbSet<Ticket> Tickets { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Aircraft>(entity =>
        {
            entity.HasIndex(e => e.ModelId, "IX_Aircraft_ModelId");

            entity.HasIndex(e => e.Registration, "IX_Aircraft_Registration").IsUnique();

            entity.Property(e => e.Registration).HasMaxLength(20);

            entity.HasOne(d => d.Model).WithMany(p => p.Aircraft)
                .HasForeignKey(d => d.ModelId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<AircraftModel>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_AircraftModels_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(80);
        });

        modelBuilder.Entity<Airport>(entity =>
        {
            entity.HasIndex(e => e.Code, "IX_Airports_Code").IsUnique();

            entity.Property(e => e.City).HasMaxLength(80);
            entity.Property(e => e.Code).HasMaxLength(3);
            entity.Property(e => e.Country).HasMaxLength(80);
            entity.Property(e => e.Name).HasMaxLength(120);
            entity.Property(e => e.TimeZoneId).HasMaxLength(80);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(120);
            entity.Property(e => e.Position).HasMaxLength(80);
            entity.Property(e => e.Qualification).HasMaxLength(120);
        });

        modelBuilder.Entity<Flight>(entity =>
        {
            entity.HasIndex(e => new { e.AircraftId, e.DepartureUtc }, "IX_Flights_AircraftId_DepartureUtc");

            entity.HasIndex(e => e.ArrivalUtc, "IX_Flights_ArrivalUtc");

            entity.HasIndex(e => e.DepartureUtc, "IX_Flights_DepartureUtc");

            entity.HasIndex(e => new { e.RouteId, e.Date }, "IX_Flights_RouteId_Date").IsUnique();

            entity.HasOne(d => d.Aircraft).WithMany(p => p.Flights)
                .HasForeignKey(d => d.AircraftId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Route).WithMany(p => p.Flights)
                .HasForeignKey(d => d.RouteId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasMany(d => d.Employees).WithMany(p => p.Flights)
                .UsingEntity<Dictionary<string, object>>(
                    "CrewAssignment",
                    r => r.HasOne<Employee>().WithMany()
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.ClientSetNull),
                    l => l.HasOne<Flight>().WithMany().HasForeignKey("FlightId"),
                    j =>
                    {
                        j.HasKey("FlightId", "EmployeeId");
                        j.ToTable("CrewAssignments");
                        j.HasIndex(new[] { "EmployeeId" }, "IX_CrewAssignments_EmployeeId");
                    });
        });

        modelBuilder.Entity<ModelApproval>(entity =>
        {
            entity.HasIndex(e => new { e.EmployeeId, e.ModelId }, "IX_ModelApprovals_EmployeeId_ModelId").IsUnique();

            entity.HasIndex(e => e.ModelId, "IX_ModelApprovals_ModelId");

            entity.HasOne(d => d.Employee).WithMany(p => p.ModelApprovals).HasForeignKey(d => d.EmployeeId);

            entity.HasOne(d => d.Model).WithMany(p => p.ModelApprovals)
                .HasForeignKey(d => d.ModelId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Route>(entity =>
        {
            entity.HasIndex(e => e.DestinationId, "IX_Routes_DestinationId");

            entity.HasIndex(e => e.Number, "IX_Routes_Number").IsUnique();

            entity.HasIndex(e => e.OriginId, "IX_Routes_OriginId");

            entity.Property(e => e.Number).HasMaxLength(16);

            entity.HasOne(d => d.Destination).WithMany(p => p.RouteDestinations)
                .HasForeignKey(d => d.DestinationId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Origin).WithMany(p => p.RouteOrigins)
                .HasForeignKey(d => d.OriginId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasIndex(e => new { e.FlightId, e.Seat }, "IX_Tickets_FlightId_Seat")
                .IsUnique()
                .HasFilter("([Status]<>'Cancelled')");

            entity.HasIndex(e => e.Number, "IX_Tickets_Number").IsUnique();

            entity.Property(e => e.Number).HasMaxLength(24);
            entity.Property(e => e.Passenger).HasMaxLength(120);
            entity.Property(e => e.Passport).HasMaxLength(24);
            entity.Property(e => e.Seat).HasMaxLength(8);
            entity.Property(e => e.Status).HasMaxLength(12);

            entity.HasOne(d => d.Flight).WithMany(p => p.Tickets)
                .HasForeignKey(d => d.FlightId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
