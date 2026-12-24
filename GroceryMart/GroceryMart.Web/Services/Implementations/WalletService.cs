using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class WalletService : IWalletService
{
    private readonly IWalletRepository _wallet;
    public WalletService(IWalletRepository wallet) => _wallet = wallet;

    public async Task<WalletViewModel> GetAsync(string userId) => new()
    {
        Balance = await _wallet.GetBalanceAsync(userId),
        Entries = (await _wallet.GetHistoryAsync(userId, 100)).Select(t => new WalletEntryViewModel
        {
            Date = t.CreatedAt, Amount = t.Amount, Note = t.Note ?? "",
            OrderId = t.OrderId, OrderNumber = t.Order?.OrderNumber
        }).ToList()
    };
}
