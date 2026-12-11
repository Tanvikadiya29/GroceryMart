using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public record CategoryWithCount(Category Category, int ProductCount);

public interface ICategoryRepository
{
    // Storefront: active categories only, in display order.
    Task<List<Category>> GetActiveAsync();

    // Admin: everything, with how many products each category holds.
    Task<List<CategoryWithCount>> GetAllWithCountAsync();

    // Tracked entity (so changes can be saved).
    Task<Category?> GetByIdAsync(int id);
    Task AddAsync(Category category);
    Task SaveAsync();
    Task<bool> SlugExistsAsync(string slug, int? excludeId = null);
}
