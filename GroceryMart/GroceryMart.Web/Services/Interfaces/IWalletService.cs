using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IWalletService
{
    Task<WalletViewModel> GetAsync(string userId);
}
