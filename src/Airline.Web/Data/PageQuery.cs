using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Data;

public sealed record PageInfo(int Number, int TotalPages, int TotalItems);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, PageInfo Page)
{
    public PagedResult<TItem> Convert<TItem>(Func<T, TItem> convert) =>
        new(Items.Select(convert).ToArray(), Page);
}

public static class PageQuery
{
    public const int PageSize = 25;

    public static async Task<PagedResult<T>> ReadPageAsync<T>(this IOrderedQueryable<T> query, int requested)
    {
        var count = await query.CountAsync();
        var last = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        var page = Math.Clamp(requested, 1, last);
        var items = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return new PagedResult<T>(items, new PageInfo(page, last, count));
    }
}
