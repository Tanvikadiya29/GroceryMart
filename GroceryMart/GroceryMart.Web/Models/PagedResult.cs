namespace GroceryMart.Web.Models;

// One page of results plus what the pager needs (current page, total pages).
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

// Small result type for service calls that can fail with a message the admin should see.
public record ServiceResult(bool Succeeded, string? Error = null);
