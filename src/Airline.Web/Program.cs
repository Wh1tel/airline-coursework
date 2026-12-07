using Airline.Web.Data;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var configuredConnection = builder.Configuration.GetConnectionString("Airline");
var connection = configuredConnection ?? new SqliteConnectionStringBuilder
{
    DataSource = Path.Combine(builder.Environment.ContentRootPath, "airline.db"),
    ForeignKeys = true
}.ToString();

builder.Services.AddDbContext<AirlineDb>(options => options.UseSqlite(connection));
builder.Services.AddControllersWithViews(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, name) => $"Проверьте значение поля «{name}».");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Заполните это поле.");
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<FlightOperations>();
builder.Services.AddScoped<BookingOperations>();
builder.Services.AddScoped<CatalogRules>();
builder.Services.AddScoped<BoardQuery>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AirlineDb>();
    var created = await db.Database.EnsureCreatedAsync();
    if (created && builder.Configuration.GetValue("DemoData", true))
        await DemoData.InsertAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

app.UseStaticFiles();
app.MapGet("/Error", () => Results.Problem("Произошла ошибка. Повторите операцию."));
app.MapControllerRoute("default", "{controller=Board}/{action=Index}/{id?}");
await app.RunAsync();
