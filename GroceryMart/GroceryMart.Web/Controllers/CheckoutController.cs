using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

// Two [Authorize] attributes: BOTH must pass. First "be logged in" (guests are sent to Login and come back here),
// then "not an admin".
[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Checkout")]
public class CheckoutController : Controller
{
    private readonly ICheckoutService _checkout;

    public CheckoutController(ICheckoutService checkout) => _checkout = checkout;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private CartOwner Owner => new(UserId, null);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = await _checkout.PrepareAsync(UserId, Owner);
        return GuardCart(model.Cart) ?? View(model);
    }

    [HttpPost("PlaceOrder"), ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel form)
    {
        if (!ModelState.IsValid)
        {
            var fresh = await _checkout.PrepareAsync(UserId, Owner);
            form.Cart = fresh.Cart;                       // the summary and saved addresses are rebuilt, never posted
            form.SavedAddresses = fresh.SavedAddresses;
            form.WalletBalance = fresh.WalletBalance;
            return GuardCart(form.Cart) ?? View("Index", form);
        }

        var result = await _checkout.PlaceOrderAsync(UserId, form);
        if (!result.Succeeded)
        {
            TempData["Toast"] = result.Error;
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Cart");
        }

        TempData["Toast"] = "Order placed. Complete the payment to confirm it.";
        TempData["ToastType"] = "success";
        return RedirectToAction("Pay", "Payment", new { orderId = result.OrderId });
    }

    // An empty cart, or items that cannot be bought, send the customer back to the cart.
    private IActionResult? GuardCart(CartViewModel cart)
    {
        if (!cart.IsEmpty && !cart.HasUnavailable) return null;

        TempData["Toast"] = cart.IsEmpty ? "Your cart is empty." : "Please remove the unavailable items first.";
        TempData["ToastType"] = "warning";
        return RedirectToAction("Index", "Cart");
    }
}
