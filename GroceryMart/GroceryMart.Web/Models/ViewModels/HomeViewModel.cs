namespace GroceryMart.Web.Models.ViewModels;

// Everything the Home page shows. Categories and products live on the Shop page now;
// Home only needs the customer reviews.
public class HomeViewModel
{
    public IReadOnlyList<ReviewViewModel> Reviews { get; set; } = new List<ReviewViewModel>();
}

public class ReviewViewModel
{
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int Rating { get; set; }          // 1 to 5 stars
    public string Text { get; set; } = string.Empty;
    public bool VerifiedBuyer { get; set; }

    // Avatar circle shows the first letter of the name.
    public string Initial => Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";
}
