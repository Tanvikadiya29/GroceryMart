namespace GroceryMart.Web.Models.ViewModels;

// One object holding everything the Home page shows, because a view takes a single model.
public class HomeViewModel
{
    public IReadOnlyList<CategoryViewModel> Categories { get; set; } = new List<CategoryViewModel>();
    public IReadOnlyList<ProductCardViewModel> Products { get; set; } = new List<ProductCardViewModel>();
}
