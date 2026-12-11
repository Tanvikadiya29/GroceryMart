using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IProductService
{
    // Returns null when a category slug was given but no such active category exists.
    Task<ProductListViewModel?> GetListAsync(string? categorySlug, int page, int pageSize);
}
