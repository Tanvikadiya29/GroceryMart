using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

// A customer reviews one of their own DELIVERED orders, once. All checks are repeated on the server in ReviewService.
[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Orders/{orderId:int}/Review")]
public class ReviewController : Controller
{
    private readonly IReviewService _reviews;
    public ReviewController(IReviewService reviews) => _reviews = reviews;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Create(int orderId)
    {
        var result = await _reviews.GetFormAsync(UserId, orderId);
        if (result.Form is not null) return View(result.Form);
        return Back(orderId, result.Error!, result.Error == "Order not found." ? "error" : "warning");
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int orderId, ReviewFormViewModel form)
    {
        form.OrderId = orderId;                                   // the URL decides the order, never a posted value

        // Product names/images come from the database, not from the browser.
        var fresh = await _reviews.GetFormAsync(UserId, orderId);
        if (fresh.Form is null) return Back(orderId, fresh.Error!, "warning");

        if (ModelState.IsValid)
        {
            var result = await _reviews.SubmitAsync(UserId, form);
            if (result.Succeeded) return Back(orderId, "Thank you! Your review was saved.", "success");
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        // Show the form again with what the customer already chose.
        foreach (var p in fresh.Form.Products)
            p.Rating = form.Products.FirstOrDefault(x => x.ProductId == p.ProductId)?.Rating ?? 0;
        fresh.Form.DeliveryRating = form.DeliveryRating;
        fresh.Form.Comment = form.Comment;
        return View(fresh.Form);
    }

    private IActionResult Back(int orderId, string message, string type)
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = type;
        return RedirectToAction("Details", "MyOrders", new { id = orderId });
    }
}
