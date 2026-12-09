using Airline.Lab03;
using Airline.Web.Data;

var builder = WebApplication.CreateBuilder(args);
var sqlServer = DatabaseStartup.Configure(builder, "airline-lab03.db");
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<TableCache>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "Airline.Lab03.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

var app = builder.Build();
if (!sqlServer)

{
    builder.Configuration["Database:Seed"] ??= "Full";
    using var scope = app.Services.CreateScope();
    await DatabaseStartup.PrepareAsync(scope.ServiceProvider.GetRequiredService<AirlineDb>(),
        builder.Configuration, TimeProvider.System);
}

app.UseSession();
app.Map("/info", branch => branch.Run(async context =>
{
    await Pages.WriteAsync(context, "Клиент",
        $"<dl><dt>Протокол</dt><dd>{Pages.Escape(context.Request.Protocol)}</dd>" +
        $"<dt>Адрес</dt><dd>{Pages.Escape(context.Connection.RemoteIpAddress?.ToString())}</dd>" +
        $"<dt>User-Agent</dt><dd>{Pages.Escape(context.Request.Headers.UserAgent.ToString())}</dd></dl>");
}));
app.Map("/searchform1", branch => branch.Run(context => SearchForm.HandleAsync(context, useSession: false)));
app.Map("/searchform2", branch => branch.Run(context => SearchForm.HandleAsync(context, useSession: true)));
app.Use(async (context, next) =>
{
    var name = context.Request.Path.Value?.Trim('/') ?? "";
    if (!TableCache.Names.Contains(name, StringComparer.OrdinalIgnoreCase))
    {
        await next(context);
        return;
    }

    var cache = context.RequestServices.GetRequiredService<TableCache>();
    var snapshot = await cache.GetAsync(name);
    await Pages.WriteAsync(context, name,
        $"<p>Сформировано: {snapshot.CreatedUtc:yyyy-MM-dd HH:mm:ss.fff} UTC. Кэш действует 288 секунд.</p>" +
        Pages.Table(snapshot.Rows));
});
app.Run(async context =>
{
    if (context.Request.Path == "/")
    {
        var links = TableCache.Names.Select(name => $"<li><a href='/{name}'>{name}</a></li>");
        await Pages.WriteAsync(context, "Авиакомпания", "<ul>" + string.Concat(links) + "</ul>");
        return;
    }

    context.Response.StatusCode = StatusCodes.Status404NotFound;
    await Pages.WriteAsync(context, "Page Not Found", "<p>Запрошенная страница отсутствует.</p>");
});
await app.RunAsync();
