namespace GroceryMart.Web.Models.ViewModels;

// Everything the Home page shows: all categories as tiles and a few featured products.
public class HomeViewModel
{
    public IReadOnlyList<CategoryViewModel> Categories { get; set; } = new List<CategoryViewModel>();
    public IReadOnlyList<ProductCardViewModel> FeaturedProducts { get; set; } = new List<ProductCardViewModel>();
}
