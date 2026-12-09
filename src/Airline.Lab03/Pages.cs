using System.Net;
using System.Text;
using System.Text.Json;

namespace Airline.Lab03;

internal static class Pages
{
    internal static string Escape(string? value) => WebUtility.HtmlEncode(value ?? "");

    internal static Task WriteAsync(HttpContext context, string title, string body)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync($$"""
            <!doctype html>
            <html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Escape(title)}} · Авиакомпания</title>
            <style>
            body{font:16px/1.5 system-ui;color:#17233a;background:#edf2f7;max-width:1060px;margin:2rem auto;padding:0 1rem}
            nav,main{background:white;border:1px solid #d5dfeb;border-radius:12px;padding:1rem 1.4rem;margin-bottom:1rem}
            nav a{display:inline-block;margin:.3rem .8rem .3rem 0;color:#145e9e} th,td{padding:.42rem .65rem;text-align:left;border-bottom:1px solid #d5dfeb}
            table{border-collapse:collapse;width:100%} .scroll{overflow:auto} th{background:#e2eef9}
            input,select{font:inherit;padding:.27rem} fieldset{margin:.7rem 0;border:1px solid #d5dfeb}
            </style></head>
            <body><nav><a href="/">Таблицы</a><a href="/info">Клиент</a><a href="/searchform1">Поиск · Cookie</a>
            <a href="/searchform2">Поиск · Session</a></nav><main><h1>{{Escape(title)}}</h1>{{body}}</main></body></html>
            """);
    }

    internal static string Table(JsonElement rows)
    {
        if (rows.GetArrayLength() == 0)
            return "<p>Записи отсутствуют.</p>";
        var html = new StringBuilder("<div class='scroll'><table><thead><tr>");
        foreach (var column in rows[0].EnumerateObject())
            html.Append("<th>").Append(Escape(column.Name)).Append("</th>");
        html.Append("</tr></thead><tbody>");
        foreach (var row in rows.EnumerateArray())
        {
            html.Append("<tr>");
            foreach (var column in row.EnumerateObject())
                html.Append("<td>").Append(Escape(column.Value.ToString())).Append("</td>");
            html.Append("</tr>");
        }
        return html.Append("</tbody></table></div>").ToString();
    }
}
