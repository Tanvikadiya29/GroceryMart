namespace GroceryMart.Web.Models.ViewModels;

// What the view needs to draw one category tile. No navigation properties, no timestamps.
public class CategoryViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}
