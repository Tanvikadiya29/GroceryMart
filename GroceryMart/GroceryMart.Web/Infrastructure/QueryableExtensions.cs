using GroceryMart.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Infrastructure;

public static class QueryableExtensions
{
    // Runs COUNT(*) then a SKIP/TAKE (OFFSET/LIMIT in SQL). An out-of-range page is clamped to the last page.
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize)
    {
        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T>(items, page, pageSize, total);
    }
}
