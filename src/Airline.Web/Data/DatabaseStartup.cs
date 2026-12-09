using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Data;

public static class DatabaseStartup
{
    public static bool Configure(WebApplicationBuilder builder, string defaultFile = "airline.db")
    {
        var configured = builder.Configuration.GetConnectionString("Airline");
        var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
        if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(configured))
                throw new InvalidOperationException("Для SQL Server задайте ConnectionStrings__Airline.");
            builder.Services.AddDbContext<AirlineDb>(options => options.UseSqlServer(configured));
            return true;
        }

        if (!provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Database:Provider должен быть SqlServer или Sqlite.");
        var sqlite = new SqliteConnectionStringBuilder(configured ?? "") { ForeignKeys = true };
        if (string.IsNullOrWhiteSpace(configured))
            sqlite.DataSource = Path.Combine(builder.Environment.ContentRootPath, defaultFile);
        builder.Services.AddDbContext<AirlineDb>(options => options.UseSqlite(sqlite.ToString()));
        return false;
    }

    public static async Task PrepareAsync(AirlineDb db, IConfiguration settings, TimeProvider clock)
    {
        var seed = settings["Database:Seed"] ?? (settings.GetValue("DemoData", true) ? "Demo" : "None");
        seed = seed.Trim().ToUpperInvariant();
        if (seed is not ("NONE" or "DEMO" or "FULL"))
            throw new InvalidOperationException("Database:Seed должен быть None, Demo или Full.");
        await db.Database.EnsureCreatedAsync();
        if (seed == "NONE")
            return;

        await using var transaction = await db.BeginWriteAsync();
        // Keep existing databases intact. Use a new database for a full demonstration.
        if (!await db.Airports.AnyAsync() && !await db.Employees.AnyAsync() && !await db.AircraftModels.AnyAsync())
        {
            await DemoData.InsertAsync(db, clock);
            db.ChangeTracker.Clear();
            if (seed == "FULL")
                await BulkDemoData.InsertAsync(db, clock);
        }
        await transaction.CommitAsync();
    }
}
