using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface IProductRepository
{
    // Storefront: active products in active categories, optionally filtered by category slug.
    Task<PagedResult<Product>> GetStorePageAsync(string? categorySlug, int page, int pageSize);

    // Storefront: a few products for the Home page.
    Task<List<Product>> GetFeaturedAsync(int count);

    // Admin: all products, including hidden ones.
    Task<PagedResult<Product>> GetAdminPageAsync(int page, int pageSize);

    // Tracked entity (so changes can be saved).
    Task<Product?> GetByIdAsync(int id);
    Task AddAsync(Product product);
    Task SaveAsync();
    Task<bool> SlugExistsAsync(string slug, int? excludeId = null);
}
