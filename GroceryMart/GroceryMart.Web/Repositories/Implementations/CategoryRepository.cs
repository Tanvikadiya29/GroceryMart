using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class CategoryRepository : ICategoryRepository
{
    private readonly GroceryMartDbContext _db;

    public CategoryRepository(GroceryMartDbContext db) => _db = db;

    public Task<List<Category>> GetActiveAsync() =>
        _db.Categories
            .AsNoTracking()               // read-only: skip change tracking, faster
            .Where(c => c.IsActive)       // hidden categories are not shown to customers
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

    public Task<List<CategoryWithCount>> GetAllWithCountAsync() =>
        _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CategoryWithCount(c, c.Products.Count))   // becomes a COUNT subquery in SQL
            .ToListAsync();

    public Task<Category?> GetByIdAsync(int id) =>
        _db.Categories.FirstOrDefaultAsync(c => c.Id == id);           // tracked on purpose

    public async Task AddAsync(Category category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
    }

    public Task SaveAsync() => _db.SaveChangesAsync();

    public Task<bool> SlugExistsAsync(string slug, int? excludeId = null) =>
        _db.Categories.AnyAsync(c => c.Slug == slug && (excludeId == null || c.Id != excludeId));
}
