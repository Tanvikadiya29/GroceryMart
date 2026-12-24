using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class WalletRepository : IWalletRepository
{
    private readonly GroceryMartDbContext _db;
    public WalletRepository(GroceryMartDbContext db) => _db = db;

    public async Task<decimal> GetBalanceAsync(string userId) =>
        await _db.WalletTransactions.Where(t => t.UserId == userId).SumAsync(t => (decimal?)t.Amount) ?? 0m;

    public Task<List<WalletTransaction>> GetHistoryAsync(string userId, int take) =>
        _db.WalletTransactions.AsNoTracking().Where(t => t.UserId == userId)
            .Include(t => t.Order)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Take(take).ToListAsync();

    public async Task<decimal> GetRefundForOrderAsync(int orderId) =>
        await _db.WalletTransactions.Where(t => t.OrderId == orderId && t.Type == (int)WalletTransactionType.Refund)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;
}
