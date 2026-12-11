using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class ProductService : IProductService
{
    private readonly ICategoryRepository _categories;
    private readonly IProductRepository _products;

    public ProductService(ICategoryRepository categories, IProductRepository products)
    {
        _categories = categories;
        _products = products;
    }

    public async Task<ProductListViewModel?> GetListAsync(string? categorySlug, int page, int pageSize)
    {
        var categories = await _categories.GetActiveAsync();

        if (!string.IsNullOrWhiteSpace(categorySlug) && !categories.Any(c => c.Slug == categorySlug))
            return null;   // unknown category -> the controller turns this into a 404

        var result = await _products.GetStorePageAsync(categorySlug, page, pageSize);

        return new ProductListViewModel
        {
            Categories = categories.Select(c => c.ToViewModel()).ToList(),
            SelectedCategory = categorySlug,
            Products = new PagedResult<ProductCardViewModel>(
                result.Items.Select(p => p.ToCard()).ToList(), result.Page, result.PageSize, result.TotalCount)
        };
    }
}
