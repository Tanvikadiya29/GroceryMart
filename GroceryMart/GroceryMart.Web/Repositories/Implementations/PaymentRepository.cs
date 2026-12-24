using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class PaymentRepository : IPaymentRepository
{
    private readonly GroceryMartDbContext _db;

    public PaymentRepository(GroceryMartDbContext db) => _db = db;

    private static DateTime Now() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Dictionary<int, (string Name, int Stock, bool Active)>> GetStockAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.Distinct().ToList();
        return (await _db.Products.AsNoTracking().Where(p => ids.Contains(p.Id))
                    .Select(p => new { p.Id, p.Name, p.StockQty, p.IsActive }).ToListAsync())
            .ToDictionary(p => p.Id, p => (p.Name, p.StockQty, p.IsActive));
    }

    public Task SetGatewayOrderIdAsync(int orderId, string gatewayOrderId) =>
        _db.Orders.Where(o => o.Id == orderId && o.Status == (int)OrderStatus.PaymentInitiated)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.RazorpayOrderId, gatewayOrderId).SetProperty(o => o.UpdatedAt, Now()));

    public async Task<MarkPaidResult> MarkPaidAsync(int orderId, string userId, string gatewayPaymentId, string signature)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var now = Now();

        // 1) Mark Paid first, and only if it is still Payment pending. If two requests arrive together (double click,
        //    refresh), only one of them changes a row; the other gets 0 and stops here, so stock is never taken twice.
        var changed = await _db.Orders
            .Where(o => o.Id == orderId && o.UserId == userId && o.Status == (int)OrderStatus.PaymentInitiated)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, (int)OrderStatus.Paid)
                .SetProperty(o => o.RazorpayPaymentId, gatewayPaymentId)
                .SetProperty(o => o.RazorpaySignature, signature)
                .SetProperty(o => o.UpdatedAt, now));
        if (changed == 0) return new MarkPaidResult(false, "This order is not waiting for payment.");

        // 2) Take the stock. The WHERE makes it atomic: it only succeeds while enough is left.
        var items = await _db.OrderItems.AsNoTracking().Where(i => i.OrderId == orderId).ToListAsync();
        foreach (var item in items)
        {
            var qty = item.Quantity;
            var rows = await _db.Products.Where(p => p.Id == item.ProductId && p.StockQty >= qty)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQty, p => p.StockQty - qty).SetProperty(p => p.UpdatedAt, now));
            if (rows == 0)
            {
                await tx.RollbackAsync();      // undo the Paid mark and any stock already taken
                return new MarkPaidResult(false, $"{item.ProductName} is no longer available in the quantity ordered.");
            }
        }

        // 3) Empty the cart (its items are removed by the database cascade).
        await _db.Carts.Where(c => c.UserId == userId).ExecuteDeleteAsync();

        await tx.CommitAsync();
        return new MarkPaidResult(true);
    }

    public async Task<bool> CancelPendingAsync(int orderId, string userId)
    {
        var order = await _db.Orders.AsNoTracking().Where(o => o.Id == orderId && o.UserId == userId)
            .Select(o => new { o.WalletUsed, o.OrderNumber }).FirstOrDefaultAsync();
        if (order is null) return false;

        await using var tx = await _db.Database.BeginTransactionAsync();
        var now = Now();
        var changed = await _db.Orders.Where(o => o.Id == orderId && o.UserId == userId && o.Status == (int)OrderStatus.PaymentInitiated)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, (int)OrderStatus.Cancelled)
                .SetProperty(o => o.CancelReason, "Cancelled by you before payment")
                .SetProperty(o => o.CancelledAt, now).SetProperty(o => o.UpdatedAt, now));
        if (changed == 0) return false;

        if (order.WalletUsed > 0)      // give back the wallet money that was held for this order
        {
            _db.WalletTransactions.Add(new WalletTransaction
            {
                UserId = userId, Amount = order.WalletUsed, Type = (int)WalletTransactionType.Refund, OrderId = orderId,
                Note = $"Wallet money returned for cancelled order {order.OrderNumber}", CreatedAt = now
            });
            await _db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    public Task SetReceiptPathAsync(int orderId, string relativePath) =>
        _db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.ReceiptPath, relativePath));
}
