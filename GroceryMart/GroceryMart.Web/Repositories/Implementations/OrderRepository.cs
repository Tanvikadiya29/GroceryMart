using GroceryMart.Web.Data;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class OrderRepository : IOrderRepository
{
    private readonly GroceryMartDbContext _db;

    public OrderRepository(GroceryMartDbContext db) => _db = db;

    public Task<PagedResult<Order>> GetAdminPageAsync(OrderStatus? status, DateOnly? from, DateOnly? to, int page, int pageSize)
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.OrderItems).AsQueryable();

        if (status is not null)
        {
            var code = (int)status.Value;
            query = query.Where(o => o.Status == code);
        }
        if (from is not null)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);              // 00:00 of the first day
            query = query.Where(o => o.PlacedAt >= start);
        }
        if (to is not null)
        {
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); // up to the end of the last day
            query = query.Where(o => o.PlacedAt < endExclusive);
        }

        return query.OrderByDescending(o => o.PlacedAt).ToPagedAsync(page, pageSize);
    }

    public async Task<Dictionary<OrderStatus, int>> GetStatusCountsAsync() =>
        (await _db.Orders.AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync())
        .ToDictionary(x => (OrderStatus)x.Status, x => x.Count);

    public Task<Order?> GetDetailsAsync(int id) =>
        _db.Orders.AsNoTracking()
            .Include(o => o.OrderItems)
            .Include(o => o.OrderTaxDetails)
            .FirstOrDefaultAsync(o => o.Id == id);

    public Task<Order?> GetByIdAsync(int id) =>
        _db.Orders.FirstOrDefaultAsync(o => o.Id == id);

    public async Task AddAsync(Order order)
    {
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();      // order, items and tax rows are saved together (one transaction)
    }

    public Task<int> CountWithPrefixAsync(string prefix) =>
        _db.Orders.CountAsync(o => o.OrderNumber.StartsWith(prefix));

    public Task<PagedResult<Order>> GetUserPageAsync(string userId, int page, int pageSize) =>
        _db.Orders.AsNoTracking().Include(o => o.OrderItems)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.PlacedAt)
            .ToPagedAsync(page, pageSize);

    public Task<Order?> GetUserDetailsAsync(string userId, int id) =>
        _db.Orders.AsNoTracking()
            .Include(o => o.OrderItems).Include(o => o.OrderTaxDetails)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

    public Task SaveAsync() => _db.SaveChangesAsync();
}
