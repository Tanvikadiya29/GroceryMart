using GroceryMart.Web.Data;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class ProductRepository : IProductRepository
{
    private readonly GroceryMartDbContext _db;

    public ProductRepository(GroceryMartDbContext db) => _db = db;

    // The "visible to customers" rule lives in one place and is reused below.
    private IQueryable<Product> StoreProducts() =>
        _db.Products
            .AsNoTracking()
            .Include(p => p.Category)     // JOIN categories so the card can show the category name
            .Where(p => p.IsActive && p.Category.IsActive);

    public Task<PagedResult<Product>> GetStorePageAsync(string? categorySlug, int page, int pageSize)
    {
        var query = StoreProducts();
        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(p => p.Category.Slug == categorySlug);

        return query
            .OrderBy(p => p.Category.DisplayOrder).ThenBy(p => p.Name)
            .ToPagedAsync(page, pageSize);
    }

    public Task<List<Product>> GetFeaturedAsync(int count) =>
        StoreProducts()
            .OrderBy(p => p.Category.DisplayOrder).ThenBy(p => p.Name)
            .Take(count)
            .ToListAsync();

    public Task<PagedResult<Product>> GetAdminPageAsync(int page, int pageSize) =>
        _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.Category.DisplayOrder).ThenBy(p => p.Name)
            .ToPagedAsync(page, pageSize);

    public Task<Product?> GetByIdAsync(int id) =>
        _db.Products.FirstOrDefaultAsync(p => p.Id == id);             // tracked on purpose

    public async Task AddAsync(Product product)
    {
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
    }

    public Task SaveAsync() => _db.SaveChangesAsync();

    public Task<bool> SlugExistsAsync(string slug, int? excludeId = null) =>
        _db.Products.AnyAsync(p => p.Slug == slug && (excludeId == null || p.Id != excludeId));
}
