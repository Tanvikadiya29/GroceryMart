using GroceryMart.Web.Data;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class ReviewRepository : IReviewRepository
{
    private readonly GroceryMartDbContext _db;
    public ReviewRepository(GroceryMartDbContext db) => _db = db;

    public Task<OrderReview?> GetByOrderAsync(int orderId) =>
        _db.OrderReviews.AsNoTracking().Include(r => r.OrderReviewItems).FirstOrDefaultAsync(r => r.OrderId == orderId);

    public async Task<Dictionary<int, string?>> GetProductImagesAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToList();
        return await _db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.ImagePath);
    }

    public async Task AddAsync(OrderReview review)
    {
        _db.OrderReviews.Add(review);                 // the review and its product ratings are saved together
        await _db.SaveChangesAsync();
    }

    public async Task<List<BestReviewRow>> GetBestAsync(decimal minOverall, int take) =>
        await _db.OrderReviews.AsNoTracking()
            .Where(r => !r.IsHidden && r.Comment != null && r.Comment != "" && r.OverallRating >= minOverall)
            .OrderByDescending(r => r.OverallRating).ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(take)
            .Select(r => new BestReviewRow(r.UserId, r.Order.ShippingCity, r.OverallRating, r.Comment!))
            .ToListAsync();

    public Task<PagedResult<OrderReview>> GetAdminPageAsync(string filter, int page, int pageSize)
    {
        var q = _db.OrderReviews.AsNoTracking().Include(r => r.Order).Include(r => r.OrderReviewItems).AsQueryable();
        if (filter == "hidden") q = q.Where(r => r.IsHidden);
        else if (filter == "visible") q = q.Where(r => !r.IsHidden);
        return q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).ToPagedAsync(page, pageSize);
    }

    public async Task<Dictionary<int, string>> GetProductNamesAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.Distinct().ToList();
        return await _db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name);
    }

    public async Task<bool> SetHiddenAsync(int reviewId, bool hidden) =>
        await _db.OrderReviews.Where(r => r.Id == reviewId).ExecuteUpdateAsync(s => s.SetProperty(r => r.IsHidden, hidden)) > 0;
}
