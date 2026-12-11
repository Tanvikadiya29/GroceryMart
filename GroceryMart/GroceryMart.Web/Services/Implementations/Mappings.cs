using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Implementations;

// Entity -> ViewModel conversions used by more than one service, kept in one place.
public static class Mappings
{
    public static CategoryViewModel ToViewModel(this Category c) =>
        new() { Id = c.Id, Name = c.Name, Slug = c.Slug };

    // Expects p.Category to be loaded (the repository does Include).
    public static ProductCardViewModel ToCard(this Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Slug = p.Slug,
        Unit = p.Unit,
        Price = p.PricePerUnit,
        CategoryName = p.Category.Name,
        ImagePath = p.ImagePath,
        InStock = p.StockQty > 0
    };
}
