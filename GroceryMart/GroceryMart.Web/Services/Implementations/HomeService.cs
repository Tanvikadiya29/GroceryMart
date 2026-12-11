using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class HomeService : IHomeService
{
    private const int FeaturedCount = 8;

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
        var featured = await _products.GetFeaturedAsync(FeaturedCount);

        return new HomeViewModel
        {
            Categories = categories.Select(c => c.ToViewModel()).ToList(),
            FeaturedProducts = featured.Select(p => p.ToCard()).ToList()
        };
    }
}
