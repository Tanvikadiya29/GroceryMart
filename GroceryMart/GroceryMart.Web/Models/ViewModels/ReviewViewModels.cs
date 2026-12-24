using System.ComponentModel.DataAnnotations;

namespace GroceryMart.Web.Models.ViewModels;

// One product line on the review form.
public class ProductRatingInput
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;   // shown only
    public string Unit { get; set; } = string.Empty;          // shown only
    public string? ImagePath { get; set; }                    // shown only
    public int Rating { get; set; }                           // 1-5, posted
}

public class ReviewFormViewModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;   // shown only

    public int DeliveryRating { get; set; }                   // 1-5, posted
    public List<ProductRatingInput> Products { get; set; } = new();

    [StringLength(500, ErrorMessage = "Your review can be at most 500 characters.")]
    public string? Comment { get; set; }
}

// What a customer (and admin) sees of a finished review.
public class ReviewSummaryViewModel
{
    public int DeliveryRating { get; set; }
    public decimal OverallRating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<(string ProductName, int Rating)> Products { get; set; } = new();
}

public class AdminReviewRowViewModel
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int DeliveryRating { get; set; }
    public decimal OverallRating { get; set; }
    public string? Comment { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; }
    public string ProductRatings { get; set; } = string.Empty;   // "Apple 5, Banana 4"
}

public class AdminReviewListViewModel
{
    public PagedResult<AdminReviewRowViewModel> Reviews { get; set; } = new(new List<AdminReviewRowViewModel>(), 1, 12, 0);
    public string Filter { get; set; } = "all";   // all | visible | hidden
}
