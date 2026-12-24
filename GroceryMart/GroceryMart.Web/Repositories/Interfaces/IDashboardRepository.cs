using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Repositories.Interfaces;

// All numbers on the admin dashboard. "Sales" = orders in Paid, Processing, Shipped or Delivered
// (Cancelled and payment-pending orders never count, and neither do the old DEMO- orders).
// Every range is [fromUtc, toUtc): from inclusive, to exclusive.
public interface IDashboardRepository
{
    Task<List<(DateTime PlacedAt, decimal Total)>> GetSalesOrdersAsync(DateTime fromUtc, DateTime toUtc);
    Task<Dictionary<int, int>> GetStatusCountsAsync(DateTime fromUtc, DateTime toUtc);   // status code -> orders
    Task<List<NamedValue>> GetTopProductsAsync(DateTime fromUtc, DateTime toUtc, int take);
    Task<List<NamedValue>> GetCategorySalesAsync(DateTime fromUtc, DateTime toUtc);
    Task<int> CountByStatusAsync(int status);
    Task<List<LowStockItem>> GetLowStockAsync(int threshold, int take);
    Task<(int Count, decimal Average)> GetReviewStatsAsync();
}
