using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface ICartRepository
{
    // The owner's cart with items and their products (tracked, so changes can be saved), or null.
    Task<Cart?> FindAsync(CartOwner owner);
    Task<Cart?> FindByGuestAsync(string guestId);
    Task<Cart?> FindByUserAsync(string userId);

    Task<Cart> CreateAsync(CartOwner owner);
    Task<Product?> GetProductAsync(int productId);           // no tracking, just to read price and stock

    void RemoveItem(CartItem item);
    void RemoveCart(Cart cart);
    Task SaveAsync();
}
