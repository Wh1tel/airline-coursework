using Airline.Web.Data;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var printSchema = args.Contains("--db-schema");
var initializeOnly = args.Contains("--init-db");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg is not "--db-schema" and not "--init-db").ToArray());
var sqlServer = DatabaseStartup.Configure(builder);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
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
    if (printSchema)
    {
        Console.WriteLine(db.Database.GenerateCreateScript());
        return;
    }
    if (initializeOnly || builder.Configuration.GetValue("Database:Initialize", !sqlServer))
        await DatabaseStartup.PrepareAsync(db, builder.Configuration, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    if (initializeOnly)
        return;
}

app.UseStaticFiles();
app.MapGet("/Error", () => Results.Problem("Произошла ошибка. Повторите операцию."));
app.MapControllerRoute("default", "{controller=Board}/{action=Index}/{id?}");
await app.RunAsync();
