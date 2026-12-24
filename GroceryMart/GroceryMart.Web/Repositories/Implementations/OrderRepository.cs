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
        // Demo orders (from the old dev seeder) stay in the database but never show in the admin list.
        var query = _db.Orders.AsNoTracking().Include(o => o.OrderItems).Where(o => !o.OrderNumber.StartsWith("DEMO-")).AsQueryable();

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
        (await _db.Orders.AsNoTracking().Where(o => !o.OrderNumber.StartsWith("DEMO-"))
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

    public async Task AddAsync(Order order, bool useWallet = false)
    {
        if (!useWallet)
        {
            _db.Orders.Add(order);
            await _db.SaveChangesAsync();      // order, items and tax rows are saved together (one transaction)
            return;
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        // One customer's orders take turns here, so two checkouts at the same moment cannot spend the same wallet money.
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({order.UserId}))");

        var balance = await _db.WalletTransactions.Where(t => t.UserId == order.UserId).SumAsync(t => (decimal?)t.Amount) ?? 0m;
        var used = Math.Max(0m, Math.Min(balance, order.GrandTotal));
        order.WalletUsed = used;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        if (used > 0)
        {
            _db.WalletTransactions.Add(new WalletTransaction
            {
                UserId = order.UserId, Amount = -used, Type = (int)WalletTransactionType.Spent, OrderId = order.Id,
                Note = $"Used for order {order.OrderNumber}", CreatedAt = order.PlacedAt
            });
            await _db.SaveChangesAsync();
        }
        await tx.CommitAsync();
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


    public async Task<CancelOrderResult> CancelByAdminAsync(int orderId, string? reason)
    {
        var order = await _db.Orders.AsNoTracking().Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return new CancelOrderResult(false, "Order not found.");

        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync();

        // Each update is conditional on the status RIGHT NOW, so two admins (or a double click) cannot both win.
        var paidStatuses = new[] { (int)OrderStatus.Paid, (int)OrderStatus.Processing };
        var cancelledPaid = await _db.Orders.Where(o => o.Id == orderId && paidStatuses.Contains(o.Status))
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, (int)OrderStatus.Cancelled)
                .SetProperty(o => o.CancelReason, cleanReason).SetProperty(o => o.CancelledAt, now).SetProperty(o => o.UpdatedAt, now)) > 0;

        if (!cancelledPaid)
        {
            var cancelledPending = await _db.Orders.Where(o => o.Id == orderId && o.Status == (int)OrderStatus.PaymentInitiated)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, (int)OrderStatus.Cancelled)
                    .SetProperty(o => o.CancelReason, cleanReason).SetProperty(o => o.CancelledAt, now).SetProperty(o => o.UpdatedAt, now)) > 0;
            if (!cancelledPending)
                return new CancelOrderResult(false, "This order can no longer be cancelled (shipped, delivered or already cancelled).");
            // Nothing was paid, so no stock to restore. Only wallet money reserved for this order goes back.
            if (order.WalletUsed > 0)
            {
                _db.WalletTransactions.Add(new WalletTransaction
                {
                    UserId = order.UserId, Amount = order.WalletUsed, Type = (int)WalletTransactionType.Refund, OrderId = order.Id,
                    Note = $"Wallet money returned for cancelled order {order.OrderNumber}", CreatedAt = now
                });
                await _db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            return new CancelOrderResult(true, UserId: order.UserId, OrderNumber: order.OrderNumber, Refunded: order.WalletUsed);
        }

        // Paid order: stock goes back (payment had deducted it) ...
        foreach (var item in order.OrderItems)
        {
            var qty = item.Quantity;
            await _db.Products.Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQty, p => p.StockQty + qty));
        }

        // ... and the customer is refunded into the wallet (the unique index allows one refund per order).
        _db.WalletTransactions.Add(new WalletTransaction
        {
            UserId = order.UserId, Amount = order.GrandTotal, Type = (int)WalletTransactionType.Refund,
            OrderId = order.Id, Note = $"Refund for cancelled order {order.OrderNumber}", CreatedAt = now
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return new CancelOrderResult(true, UserId: order.UserId, OrderNumber: order.OrderNumber, Refunded: order.GrandTotal);
    }
    public Task SaveAsync() => _db.SaveChangesAsync();

    // ----- delivery agent flow. Each change is ONE conditional UPDATE, so two clicks can never both win. -----
    private static DateTime Now() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<bool> ShipAsync(int orderId, string agentId)
    {
        var now = Now();
        return await _db.Orders.Where(o => o.Id == orderId && o.Status == (int)OrderStatus.Processing)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, (int)OrderStatus.Shipped)
                                      .SetProperty(o => o.DeliveryAgentId, agentId)
                                      .SetProperty(o => o.UpdatedAt, now)) > 0;
    }

    public async Task<bool> ReassignAsync(int orderId, string agentId)
    {
        var now = Now();
        return await _db.Orders.Where(o => o.Id == orderId && o.Status == (int)OrderStatus.Shipped)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.DeliveryAgentId, agentId).SetProperty(o => o.UpdatedAt, now)) > 0;
    }

    public async Task<bool> MarkDeliveredAsync(int orderId, string agentId)
    {
        var now = Now();
        return await _db.Orders.Where(o => o.Id == orderId && o.DeliveryAgentId == agentId && o.Status == (int)OrderStatus.Shipped)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, (int)OrderStatus.Delivered)
                                      .SetProperty(o => o.DeliveredAt, now)
                                      .SetProperty(o => o.UpdatedAt, now)) > 0;
    }

    public Task<List<Order>> GetAgentOrdersAsync(string agentId, bool delivered, int take)
    {
        var status = delivered ? (int)OrderStatus.Delivered : (int)OrderStatus.Shipped;
        return _db.Orders.AsNoTracking().Include(o => o.OrderItems)
            .Where(o => o.DeliveryAgentId == agentId && o.Status == status)
            .OrderByDescending(o => o.UpdatedAt).Take(take).ToListAsync();
    }

    public Task<Order?> GetAgentOrderAsync(string agentId, int id) =>
        _db.Orders.AsNoTracking().Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id && o.DeliveryAgentId == agentId && (o.Status == (int)OrderStatus.Shipped || o.Status == (int)OrderStatus.Delivered));

    public async Task<Dictionary<string, int>> GetOpenCountsByAgentAsync() =>
        await _db.Orders.AsNoTracking().Where(o => o.Status == (int)OrderStatus.Shipped && o.DeliveryAgentId != null)
            .GroupBy(o => o.DeliveryAgentId!).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
}
