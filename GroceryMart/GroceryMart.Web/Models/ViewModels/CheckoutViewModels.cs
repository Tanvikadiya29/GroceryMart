using System.ComponentModel.DataAnnotations;

namespace GroceryMart.Web.Models.ViewModels;

public class CheckoutViewModel
{
    // ----- the form the customer fills in (posted back) -----
    [Required, StringLength(500), Display(Name = "Delivery address")]
    public string Address { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, Display(Name = "Pincode")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter a valid 6-digit pincode.")]
    public string Pincode { get; set; } = string.Empty;

    // ----- shown on the page, never posted (rebuilt by the server on every request) -----
    public CartViewModel Cart { get; set; } = new();
}

// A row in "My orders".
public class MyOrderRowViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime PlacedAt { get; set; }
    public int ItemCount { get; set; }
    public decimal GrandTotal { get; set; }
    public Models.Enums.OrderStatus Status { get; set; }
}

public class MyOrderListViewModel
{
    public PagedResult<MyOrderRowViewModel> Orders { get; set; } = new(new List<MyOrderRowViewModel>(), 1, 10, 0);
}
