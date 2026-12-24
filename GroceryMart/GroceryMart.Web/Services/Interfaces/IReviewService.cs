using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public record ReviewFormResult(ReviewFormViewModel? Form, string? Error);

public interface IReviewService
{
    // Customer. The form is returned only for the owner's DELIVERED order that has no review yet.
    Task<ReviewFormResult> GetFormAsync(string userId, int orderId);
    Task<ServiceResult> SubmitAsync(string userId, ReviewFormViewModel form);
    Task<ReviewSummaryViewModel?> GetSummaryAsync(int orderId);

    // Home page
    Task<IReadOnlyList<ReviewViewModel>> GetBestForHomeAsync();

    // Admin
    Task<AdminReviewListViewModel> GetAdminListAsync(string filter, int page, int pageSize);
    Task<bool> SetHiddenAsync(int reviewId, bool hidden);
}
