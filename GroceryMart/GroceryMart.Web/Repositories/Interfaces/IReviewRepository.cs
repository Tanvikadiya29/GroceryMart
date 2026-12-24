using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public record BestReviewRow(string UserId, string City, decimal Overall, string Comment);

public interface IReviewRepository
{
    Task<OrderReview?> GetByOrderAsync(int orderId);                       // read-only, with product ratings
    Task<Dictionary<int, string?>> GetProductImagesAsync(IEnumerable<int> productIds);
    Task AddAsync(OrderReview review);                                      // throws DbUpdateException on a second review of the same order

    // Home page: visible, with text, overall >= minOverall, best first.
    Task<List<BestReviewRow>> GetBestAsync(decimal minOverall, int take);

    // Admin
    Task<PagedResult<OrderReview>> GetAdminPageAsync(string filter, int page, int pageSize);
    Task<Dictionary<int, string>> GetProductNamesAsync(IEnumerable<int> productIds);
    Task<bool> SetHiddenAsync(int reviewId, bool hidden);
}
