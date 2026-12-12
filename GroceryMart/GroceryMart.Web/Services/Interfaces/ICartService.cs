using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface ICartService
{
    // owner == null means "a guest who has never added anything": an empty cart.
    Task<CartViewModel> GetCartAsync(CartOwner? owner);
    Task<int> GetCountAsync(CartOwner? owner);

    Task<CartActionResult> AddAsync(CartOwner owner, int productId, int quantity);
    Task<CartActionResult> SetQuantityAsync(CartOwner owner, int productId, int quantity);   // 0 removes
    Task<CartActionResult> RemoveAsync(CartOwner owner, int productId);

    // On login: move the guest's items into the customer's cart.
    Task MergeGuestCartAsync(string guestId, string userId);
}
