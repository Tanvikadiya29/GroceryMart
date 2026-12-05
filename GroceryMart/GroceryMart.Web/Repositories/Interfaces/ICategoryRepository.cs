using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<List<Category>> GetActiveAsync();
}
