using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

// Guests and customers may use the cart; admins may not (server-side, not just hidden buttons).
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Cart")]
public class CartController : Controller
{
    private readonly ICartService _cart;
    private readonly ICartOwnerAccessor _owner;

    public CartController(ICartService cart, ICartOwnerAccessor owner)
    {
        _cart = cart;
        _owner = owner;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _cart.GetCartAsync(_owner.Resolve(create: false)));

    // The three actions below are called by JavaScript (fetch) and answer with JSON.
    // The anti-forgery token travels in a request header; see cart.js.
    [HttpPost("Add"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1) =>
        Json(await _cart.AddAsync(_owner.Resolve(create: true)!, productId, quantity));

    [HttpPost("Update"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity) =>
        Json(await _cart.SetQuantityAsync(_owner.Resolve(create: true)!, productId, quantity));

    [HttpPost("Remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId) =>
        Json(await _cart.RemoveAsync(_owner.Resolve(create: true)!, productId));
}
