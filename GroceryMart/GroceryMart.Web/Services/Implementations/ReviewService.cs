using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Services.Implementations;

public class ReviewService : IReviewService
{
    public const decimal HomeMinOverall = 4m;     // the home page shows only reviews averaging 4 stars or more
    public const int HomeCount = 6;

    private readonly IReviewRepository _reviews;
    private readonly IOrderRepository _orders;
    private readonly UserManager<AppUser> _users;

    public ReviewService(IReviewRepository reviews, IOrderRepository orders, UserManager<AppUser> users)
    {
        _reviews = reviews;
        _orders = orders;
        _users = users;
    }

    // ---------- customer ----------

    public async Task<ReviewFormResult> GetFormAsync(string userId, int orderId)
    {
        var order = await _orders.GetUserDetailsAsync(userId, orderId);          // other people's orders are invisible
        if (order is null) return new ReviewFormResult(null, "Order not found.");
        if ((OrderStatus)order.Status != OrderStatus.Delivered) return new ReviewFormResult(null, "You can review an order after it is delivered.");
        if (await _reviews.GetByOrderAsync(orderId) is not null) return new ReviewFormResult(null, "You have already reviewed this order.");

        var images = await _reviews.GetProductImagesAsync(order.OrderItems.Select(i => i.ProductId));
        return new ReviewFormResult(new ReviewFormViewModel
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Products = order.OrderItems.Select(i => new ProductRatingInput
            {
                ProductId = i.ProductId, ProductName = i.ProductName, Unit = i.Unit,
                ImagePath = images.GetValueOrDefault(i.ProductId)
            }).ToList()
        }, null);
    }

    public async Task<ServiceResult> SubmitAsync(string userId, ReviewFormViewModel form)
    {
        var order = await _orders.GetUserDetailsAsync(userId, form.OrderId);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if ((OrderStatus)order.Status != OrderStatus.Delivered) return new ServiceResult(false, "You can review an order after it is delivered.");
        if (await _reviews.GetByOrderAsync(order.Id) is not null) return new ServiceResult(false, "You have already reviewed this order.");

        if (form.DeliveryRating is < 1 or > 5) return new ServiceResult(false, "Please rate the delivery from 1 to 5 stars.");

        // The posted product list must match the order exactly: every product rated once, nothing extra.
        var expected = order.OrderItems.Select(i => i.ProductId).Distinct().OrderBy(x => x).ToList();
        var posted = form.Products.Select(p => p.ProductId).OrderBy(x => x).ToList();
        if (!expected.SequenceEqual(posted)) return new ServiceResult(false, "The products do not match this order. Please reload the page.");
        if (form.Products.Any(p => p.Rating is < 1 or > 5)) return new ServiceResult(false, "Please rate every product from 1 to 5 stars.");

        var comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim();
        if (comment is { Length: > 500 }) return new ServiceResult(false, "Your review can be at most 500 characters.");

        var overall = Math.Round((form.DeliveryRating + (decimal)form.Products.Average(p => p.Rating)) / 2m, 2, MidpointRounding.AwayFromZero);
        var review = new OrderReview
        {
            OrderId = order.Id, UserId = userId, DeliveryRating = (short)form.DeliveryRating, OverallRating = overall,
            Comment = comment, IsHidden = false,
            CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified),
            OrderReviewItems = form.Products.Select(p => new OrderReviewItem { ProductId = p.ProductId, Rating = (short)p.Rating }).ToList()
        };

        try { await _reviews.AddAsync(review); }
        catch (DbUpdateException) { return new ServiceResult(false, "You have already reviewed this order."); }   // double submit: the unique index said no
        return new ServiceResult(true);
    }

    public async Task<ReviewSummaryViewModel?> GetSummaryAsync(int orderId)
    {
        var r = await _reviews.GetByOrderAsync(orderId);
        if (r is null) return null;
        var names = await _reviews.GetProductNamesAsync(r.OrderReviewItems.Select(i => i.ProductId));
        return new ReviewSummaryViewModel
        {
            DeliveryRating = r.DeliveryRating, OverallRating = r.OverallRating, Comment = r.Comment, CreatedAt = r.CreatedAt,
            Products = r.OrderReviewItems.Select(i => (names.GetValueOrDefault(i.ProductId, "Product"), (int)i.Rating)).ToList()
        };
    }

    // ---------- home page ----------

    public async Task<IReadOnlyList<ReviewViewModel>> GetBestForHomeAsync()
    {
        var rows = await _reviews.GetBestAsync(HomeMinOverall, HomeCount);
        var list = new List<ReviewViewModel>();
        foreach (var row in rows)
        {
            var user = await _users.FindByIdAsync(row.UserId);
            list.Add(new ReviewViewModel
            {
                Name = ShortName(user?.FullName),
                City = row.City,
                Rating = (int)Math.Round(row.Overall, MidpointRounding.AwayFromZero),
                Text = row.Comment,
                VerifiedBuyer = true          // only delivered orders can be reviewed
            });
        }
        return list;
    }

    // "Rahul Sharma" -> "Rahul S."  (the full name of a customer is never shown publicly)
    private static string ShortName(string? full)
    {
        var parts = (full ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "Customer";
        return parts.Length == 1 ? parts[0] : $"{parts[0]} {parts[^1][0]}.";
    }

    // ---------- admin ----------

    public async Task<AdminReviewListViewModel> GetAdminListAsync(string filter, int page, int pageSize)
    {
        filter = filter is "visible" or "hidden" ? filter : "all";
        var result = await _reviews.GetAdminPageAsync(filter, page, pageSize);
        var names = await _reviews.GetProductNamesAsync(result.Items.SelectMany(r => r.OrderReviewItems).Select(i => i.ProductId));

        var rows = new List<AdminReviewRowViewModel>();
        foreach (var r in result.Items)
        {
            var user = await _users.FindByIdAsync(r.UserId);
            rows.Add(new AdminReviewRowViewModel
            {
                Id = r.Id, OrderId = r.OrderId, OrderNumber = r.Order.OrderNumber, CustomerName = user?.FullName ?? "(deleted user)",
                DeliveryRating = r.DeliveryRating, OverallRating = r.OverallRating, Comment = r.Comment, IsHidden = r.IsHidden, CreatedAt = r.CreatedAt,
                ProductRatings = string.Join(", ", r.OrderReviewItems.Select(i => $"{names.GetValueOrDefault(i.ProductId, "Product")} {i.Rating}★"))
            });
        }
        return new AdminReviewListViewModel
        {
            Filter = filter,
            Reviews = new PagedResult<AdminReviewRowViewModel>(rows, result.Page, result.PageSize, result.TotalCount)
        };
    }

    public Task<bool> SetHiddenAsync(int reviewId, bool hidden) => _reviews.SetHiddenAsync(reviewId, hidden);
}
