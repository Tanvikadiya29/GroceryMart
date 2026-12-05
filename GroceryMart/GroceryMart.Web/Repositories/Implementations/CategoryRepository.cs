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
            .Where(c => c.IsActive)       // soft-deleted rows are hidden
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();               // the SQL runs here, without blocking the thread
}
