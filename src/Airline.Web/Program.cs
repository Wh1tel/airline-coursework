using Airline.Web.Data;
using Airline.Web.Labs;
using Airline.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var printSchema = args.Contains("--db-schema");
var initializeOnly = args.Contains("--init-db");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg is not "--db-schema" and not "--init-db").ToArray());
var stage = new LabStage(builder.Configuration.GetValue("Lab", 0));
var sqliteFile = stage.Number == 0 ? "airline.db" : $"airline-lab{stage.Number:00}.db";
var sqlServer = DatabaseStartup.Configure(builder, sqliteFile);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
builder.Services.AddSingleton(stage);
builder.Services.AddControllersWithViews(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, name) => $"Проверьте значение поля «{name}».");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Заполните это поле.");
    if (stage.Number == 4)
        options.CacheProfiles.Add("Lab04", new CacheProfile { Duration = 2 * 24 + 240, Location = ResponseCacheLocation.Any });
    if (stage.Number == 5)
        options.Filters.Add<Lab05Filters>();
}).ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new StageControllers(stage)));

if (stage.Number == 4)
{
    builder.Services.AddResponseCaching();
    builder.Services.AddSingleton<Lab04Database>();
}
if (stage.Number == 5)
    Lab05Identity.Register(builder);
if (stage.Number == 6)
    builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    { Title = "Авиакомпания · Web API", Version = "v1" }));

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
    if (stage.Number == 4)
    {
        if (initializeOnly)
            await app.Services.GetRequiredService<Lab04Database>().EnsureReadyAsync();
    }
    else if (initializeOnly || builder.Configuration.GetValue("Database:Initialize", !sqlServer))
    {
        await DatabaseStartup.PrepareAsync(db, builder.Configuration, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
    if (initializeOnly)
        return;
}

if (stage.Number != 6)
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/lab6"))
            context.Response.StatusCode = StatusCodes.Status404NotFound;
        else
            await next(context);
    });

app.UseStaticFiles();
app.UseRouting();
if (stage.Number == 4)
{
    app.UseResponseCaching();
    app.UseMiddleware<Lab04InitializationMiddleware>();
}
if (stage.Number == 5)
{
    await Lab05Identity.PrepareAsync(app);
    app.UseSession();
    app.UseAuthentication();
    app.UseAuthorization();
}
if (stage.Number == 6)
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/lab6/index.html"));
    app.MapControllers();
}
else
{
    app.MapControllerRoute("default", $"{{controller={stage.DefaultController}}}/{{action=Index}}/{{id?}}");
}
app.MapGet("/Error", () => Results.Problem("Произошла ошибка. Повторите операцию.")).AllowAnonymous();
await app.RunAsync();
