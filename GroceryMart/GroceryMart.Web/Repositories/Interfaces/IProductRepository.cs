using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface IProductRepository
{
    Task<List<Product>> GetActiveWithCategoryAsync();
}
