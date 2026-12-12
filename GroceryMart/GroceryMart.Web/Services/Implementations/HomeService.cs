using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class HomeService : IHomeService
{
    // SAMPLE reviews for now. When real reviews exist (a reviews table), only this method changes:
    // load them from a repository instead; the controller and the view stay the same.
    public HomeViewModel GetHome() => new()
    {
        Reviews = new List<ReviewViewModel>
        {
            new() { Name = "Priya Shah", City = "Ahmedabad", Rating = 5, VerifiedBuyer = true,
                    Text = "Vegetables arrived fresher than what I get from the market. Delivery was well before the time promised." },
            new() { Name = "Rahul Mehta", City = "Surat", Rating = 5, VerifiedBuyer = true,
                    Text = "Easy to order, clear prices and the tax breakdown on the invoice was a nice touch." },
            new() { Name = "Anjali Patel", City = "Vadodara", Rating = 4, VerifiedBuyer = true,
                    Text = "Good range of dairy and bakery items. One item was out of stock but it was marked clearly before I paid." },
            new() { Name = "Karan Desai", City = "Rajkot", Rating = 5, VerifiedBuyer = false,
                    Text = "Packaging was neat and nothing was squashed. The delivery partner was polite and quick." },
            new() { Name = "Neha Joshi", City = "Gandhinagar", Rating = 4, VerifiedBuyer = true,
                    Text = "Fruit quality is consistently good. I now do my whole weekly shop here." },
            new() { Name = "Amit Trivedi", City = "Ahmedabad", Rating = 5, VerifiedBuyer = true,
                    Text = "Free delivery above 500 rupees makes the weekly grocery run really worth it." }
        }
    };
}
