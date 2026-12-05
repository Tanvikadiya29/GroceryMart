using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class HomeService : IHomeService
{
    private readonly ICategoryRepository _categories;
    private readonly IProductRepository _products;

    public HomeService(ICategoryRepository categories, IProductRepository products)
    {
        _categories = categories;
        _products = products;
    }

    public async Task<HomeViewModel> GetHomeAsync()
    {
        var categories = await _categories.GetActiveAsync();
        var products = await _products.GetActiveWithCategoryAsync();

        // Entity -> ViewModel mapping happens here, so the view never sees EF entities.
        return new HomeViewModel
        {
            Categories = categories
                .Select(c => new CategoryViewModel { Id = c.Id, Name = c.Name, Slug = c.Slug })
                .ToList(),
            Products = products
                .Select(p => new ProductCardViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,
                    Unit = p.Unit,
                    Price = p.PricePerUnit,
                    CategoryName = p.Category.Name,
                    InStock = p.StockQty > 0
                })
                .ToList()
        };
    }
}
