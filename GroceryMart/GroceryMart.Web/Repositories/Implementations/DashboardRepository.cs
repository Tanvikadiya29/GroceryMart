using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class DashboardRepository : IDashboardRepository
{
    private static readonly int[] SalesStatuses =
        { (int)OrderStatus.Paid, (int)OrderStatus.Processing, (int)OrderStatus.Shipped, (int)OrderStatus.Delivered };

    private readonly GroceryMartDbContext _db;
    public DashboardRepository(GroceryMartDbContext db) => _db = db;

    private IQueryable<Models.Entities.Order> Orders(DateTime from, DateTime to) =>
        _db.Orders.AsNoTracking().Where(o => o.PlacedAt >= from && o.PlacedAt < to && !o.OrderNumber.StartsWith("DEMO-"));

    private IQueryable<Models.Entities.Order> SalesOrders(DateTime from, DateTime to) =>
        Orders(from, to).Where(o => SalesStatuses.Contains(o.Status));

    public async Task<List<(DateTime PlacedAt, decimal Total)>> GetSalesOrdersAsync(DateTime fromUtc, DateTime toUtc) =>
        (await SalesOrders(fromUtc, toUtc).Select(o => new { o.PlacedAt, o.GrandTotal }).ToListAsync())
            .Select(x => (x.PlacedAt, x.GrandTotal)).ToList();

    public async Task<Dictionary<int, int>> GetStatusCountsAsync(DateTime fromUtc, DateTime toUtc) =>
        await Orders(fromUtc, toUtc).GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

    // Item sales BEFORE tax (price x quantity), so the numbers compare products fairly.
    public async Task<List<NamedValue>> GetTopProductsAsync(DateTime fromUtc, DateTime toUtc, int take) =>
        await _db.OrderItems.AsNoTracking()
            .Where(i => SalesStatuses.Contains(i.Order.Status) && i.Order.PlacedAt >= fromUtc && i.Order.PlacedAt < toUtc
                        && !i.Order.OrderNumber.StartsWith("DEMO-"))
            .GroupBy(i => i.ProductId)
            .Select(g => new NamedValue { Name = g.Max(i => i.ProductName)!, Value = g.Sum(i => i.LineTotal), Quantity = g.Sum(i => i.Quantity) })
            .OrderByDescending(x => x.Value).Take(take).ToListAsync();

    public async Task<List<NamedValue>> GetCategorySalesAsync(DateTime fromUtc, DateTime toUtc) =>
        await _db.OrderItems.AsNoTracking()
            .Where(i => SalesStatuses.Contains(i.Order.Status) && i.Order.PlacedAt >= fromUtc && i.Order.PlacedAt < toUtc
                        && !i.Order.OrderNumber.StartsWith("DEMO-"))
            .GroupBy(i => i.Product.Category.Name)
            .Select(g => new NamedValue { Name = g.Key, Value = g.Sum(i => i.LineTotal), Quantity = g.Sum(i => i.Quantity) })
            .OrderByDescending(x => x.Value).ToListAsync();

    public Task<int> CountByStatusAsync(int status) =>
        _db.Orders.CountAsync(o => o.Status == status && !o.OrderNumber.StartsWith("DEMO-"));

    public async Task<List<LowStockItem>> GetLowStockAsync(int threshold, int take) =>
        await _db.Products.AsNoTracking().Where(p => p.IsActive && p.StockQty <= threshold)
            .OrderBy(p => p.StockQty).ThenBy(p => p.Name).Take(take)
            .Select(p => new LowStockItem { Name = p.Name, Stock = p.StockQty, Unit = p.Unit }).ToListAsync();

    public async Task<(int Count, decimal Average)> GetReviewStatsAsync()
    {
        var stats = await _db.OrderReviews.AsNoTracking().GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Avg = g.Average(r => r.OverallRating) }).FirstOrDefaultAsync();
        return stats is null ? (0, 0m) : (stats.Count, Math.Round(stats.Avg, 1));
    }
}
