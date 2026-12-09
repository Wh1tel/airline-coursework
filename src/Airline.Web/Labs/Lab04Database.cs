using Airline.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Labs;

public sealed class Lab04Database(IServiceScopeFactory scopeFactory, TimeProvider clock)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _ready;

    public async Task EnsureReadyAsync()
    {
        if (_ready)
            return;

        await _gate.WaitAsync();
        try
        {
            if (_ready)
                return;

            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AirlineDb>();
            if (db.Database.IsSqlServer())
                await db.Database.MigrateAsync();
            else
                await db.Database.EnsureCreatedAsync();

            await using var transaction = await db.BeginWriteAsync();
            if (!await db.Airports.AnyAsync())
                await BulkDemoData.InsertAsync(db, clock, directorySize: 500, detailSize: 20_000);
            await transaction.CommitAsync();
            _ready = true;
        }
        finally
        {
            _gate.Release();
        }
    }
}

public sealed class Lab04InitializationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, Lab04Database database)
    {
        await database.EnsureReadyAsync();
        await next(context);
    }
}
