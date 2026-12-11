namespace GroceryMart.Web.Models.ViewModels;

// The Shop page (/Product): one page of product cards plus the category chips and which one is selected.
public class ProductListViewModel
{
    public PagedResult<ProductCardViewModel> Products { get; set; } = new(new List<ProductCardViewModel>(), 1, 12, 0);
    public IReadOnlyList<CategoryViewModel> Categories { get; set; } = new List<CategoryViewModel>();
    public string? SelectedCategory { get; set; }
}

// Input for the shared _Pagination partial. UrlFor builds the link for a given page number,
// so the same pager works for the Shop page and the admin lists.
public record PaginationViewModel(int Page, int TotalPages, Func<int, string> UrlFor);
