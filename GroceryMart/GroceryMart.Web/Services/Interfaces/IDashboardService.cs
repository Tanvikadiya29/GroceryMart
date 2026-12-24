using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IDashboardService
{
    // range: "7", "30", "90" or "custom" (then from/to are used). Anything else falls back to 30 days.
    Task<DashboardViewModel> GetAsync(string? range, DateOnly? from, DateOnly? to);
}
