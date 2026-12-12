using GroceryMart.Web.Data;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class CartRepository : ICartRepository
{
    private readonly GroceryMartDbContext _db;

    public CartRepository(GroceryMartDbContext db) => _db = db;

    private IQueryable<Cart> WithItems() =>
        _db.Carts.Include(c => c.CartItems).ThenInclude(i => i.Product);

    public Task<Cart?> FindAsync(CartOwner owner) =>
        owner.UserId is not null ? FindByUserAsync(owner.UserId) : FindByGuestAsync(owner.GuestId!);

    public Task<Cart?> FindByGuestAsync(string guestId) =>
        WithItems().FirstOrDefaultAsync(c => c.SessionId == guestId && c.UserId == null);

    public Task<Cart?> FindByUserAsync(string userId) =>
        WithItems().FirstOrDefaultAsync(c => c.UserId == userId);

    public async Task<Cart> CreateAsync(CartOwner owner)
    {
        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        var cart = new Cart { UserId = owner.UserId, SessionId = owner.UserId is null ? owner.GuestId : null, CreatedAt = now, UpdatedAt = now };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public Task<Product?> GetProductAsync(int productId) =>
        _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);

    public void RemoveItem(CartItem item) => _db.CartItems.Remove(item);
    public void RemoveCart(Cart cart) => _db.Carts.Remove(cart);

    public Task SaveAsync() => _db.SaveChangesAsync();
}
