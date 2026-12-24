using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class HomeService : IHomeService
{
    private readonly IReviewService _reviews;
    public HomeService(IReviewService reviews) => _reviews = reviews;

    // The 6 best real customer reviews (see ReviewService for the rule).
    public async Task<HomeViewModel> GetHomeAsync() => new() { Reviews = await _reviews.GetBestForHomeAsync() };
}
