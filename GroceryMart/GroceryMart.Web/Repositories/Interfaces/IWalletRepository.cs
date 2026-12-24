using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface IWalletRepository
{
    Task<decimal> GetBalanceAsync(string userId);                          // SUM of the ledger: there is no stored balance
    Task<List<WalletTransaction>> GetHistoryAsync(string userId, int take);
    Task<decimal> GetRefundForOrderAsync(int orderId);                     // 0 when the order was not refunded
}
