using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class ProductRepository : IProductRepository
{
    private readonly GroceryMartDbContext _db;

    public ProductRepository(GroceryMartDbContext db) => _db = db;

    public Task<List<Product>> GetActiveWithCategoryAsync() =>
        _db.Products
            .AsNoTracking()
            .Include(p => p.Category)     // JOIN categories so the card can show the category name
            .Where(p => p.IsActive && p.Category.IsActive)
            .OrderBy(p => p.Category.DisplayOrder)
            .ThenBy(p => p.Name)
            .ToListAsync();
}
