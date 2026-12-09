using System.Text.Json;
using Airline.Web.Models;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Airline.Web.Labs;

public sealed record SavedFilter(string? Query, DateOnly? Date, FlightStatus? Status);

public sealed class Lab05Filters : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is ControllerActionDescriptor { ActionName: "Index" } action &&
            HttpMethods.IsGet(context.HttpContext.Request.Method) &&
            action.Parameters.Any(parameter => parameter.Name == "q") &&
            context.ModelState.IsValid)
        {
            var http = context.HttpContext;
            var user = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var key = $"Airline.Filter.{user}.{action.ControllerName}";
            if (http.Request.Query.ContainsKey("reset"))
                http.Session.Remove(key);
            else if (http.Request.Query.ContainsKey("q") || http.Request.Query.ContainsKey("date") ||
                http.Request.Query.ContainsKey("status"))
            {
                context.ActionArguments.TryGetValue("q", out var rawQuery);
                var query = rawQuery as string;
                if (query?.Length > 120)
                    query = query[..120];
                context.ActionArguments.TryGetValue("date", out var date);
                context.ActionArguments.TryGetValue("status", out var status);
                http.Session.SetString(key, JsonSerializer.Serialize(new SavedFilter(query,
                    date as DateOnly?,
                    status as FlightStatus?)));
            }
            else if (http.Session.GetString(key) is { } json && JsonSerializer.Deserialize<SavedFilter>(json) is { } saved)
            {
                context.ActionArguments["q"] = saved.Query;
                if (action.Parameters.Any(parameter => parameter.Name == "date"))
                    context.ActionArguments["date"] = saved.Date;
                if (action.Parameters.Any(parameter => parameter.Name == "status"))
                    context.ActionArguments["status"] = saved.Status;
            }
        }
        await next();
    }
}
