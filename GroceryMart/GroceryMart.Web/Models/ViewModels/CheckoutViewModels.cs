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

    // Optional: also keep this address in "My addresses" (Home/Work only if that slot is still free).
    public bool UseWallet { get; set; }                     // "pay with my wallet balance" tick (the server decides how much)
    public bool SaveToProfile { get; set; }
    public Models.Enums.AddressType SaveAs { get; set; } = Models.Enums.AddressType.Other;

    // ----- shown on the page, never posted (rebuilt by the server on every request) -----
    public List<AddressFormViewModel> SavedAddresses { get; set; } = new();
    public decimal WalletBalance { get; set; }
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
