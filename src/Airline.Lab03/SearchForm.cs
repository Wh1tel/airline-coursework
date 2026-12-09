using System.Text;
using System.Text.Json;
using Airline.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace Airline.Lab03;

public sealed record RouteSearch(string Number, string Airport, string Direction);

internal static class SearchForm
{
    private const string StateKey = "Airline.Lab03.Search";

    internal static async Task HandleAsync(HttpContext context, bool useSession)
    {
        var db = context.RequestServices.GetRequiredService<AirlineDb>();
        var airportCodes = await db.Airports.OrderBy(a => a.Code).Select(a => a.Code).ToListAsync();
        var request = context.Request.Query;
        var state = request.ContainsKey("apply")
            ? Normalize(new(request["number"].ToString(), request["airport"].ToString(), request["direction"].ToString()), airportCodes)
            : Normalize(ReadState(context, useSession), airportCodes);
        if (request.ContainsKey("apply"))
        {
            var json = JsonSerializer.Serialize(state);
            if (useSession)
                context.Session.SetString(StateKey, json);
            else
                context.Response.Cookies.Append(StateKey, json, new CookieOptions
                {
                    HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = context.Request.IsHttps,
                    MaxAge = TimeSpan.FromDays(7)
                });
        }

        var path = useSession ? "/searchform2" : "/searchform1";
        var form = new StringBuilder($"<form action='{path}' method='get'>");
        form.Append($"<label>Номер рейса <input type='text' name='number' maxlength='16' value='{Pages.Escape(state.Number)}'></label> ");
        form.Append("<label>Аэропорт <select name='airport'><option value=''>Все</option>");
        foreach (var code in airportCodes)
            form.Append($"<option{(state.Airport == code ? " selected" : "")}>{Pages.Escape(code)}</option>");
        form.Append("</select></label><fieldset><legend>Направление</legend>");
        form.Append($"<label><input type='radio' name='direction' value='out'{(state.Direction == "out" ? " checked" : "")}> Вылет</label> ");
        form.Append($"<label><input type='radio' name='direction' value='in'{(state.Direction == "in" ? " checked" : "")}> Прилёт</label>");
        form.Append("</fieldset><input type='submit' name='apply' value='Найти'></form>");

        var routes = db.Routes.AsNoTracking().Where(r => r.Number.Contains(state.Number));
        if (state.Airport.Length > 0)
            routes = state.Direction == "in"
                ? routes.Where(r => r.Destination.Code == state.Airport)
                : routes.Where(r => r.Origin.Code == state.Airport);
        var results = await routes.OrderBy(r => r.Number).Take(20)
            .Select(r => new { r.Number, Origin = r.Origin.Code, Destination = r.Destination.Code, r.BasePrice }).ToListAsync();
        await Pages.WriteAsync(context, useSession ? "Поиск · Session" : "Поиск · Cookie",
            form.Append("<h2>Результаты поиска</h2>").Append(Pages.Table(JsonSerializer.SerializeToElement(results))).ToString());
    }

    private static RouteSearch? ReadState(HttpContext context, bool useSession)
    {
        var cookie = context.Request.Cookies[StateKey];
        var session = context.Session.GetString(StateKey);
        return Deserialize(useSession ? session : cookie) ?? Deserialize(useSession ? cookie : session);
    }

    private static RouteSearch? Deserialize(string? json)
    {
        if (json is null)
            return null;
        try { return JsonSerializer.Deserialize<RouteSearch>(json); }
        catch (JsonException) { return null; }
    }

    private static RouteSearch Normalize(RouteSearch? state, List<string> codes)
    {
        var number = state?.Number?.Trim() ?? "";
        var code = state?.Airport ?? "";
        return new(number[..Math.Min(number.Length, 16)], codes.Contains(code) ? code : "",
            state?.Direction == "in" ? "in" : "out");
    }
}
