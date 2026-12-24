using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

// The customer's own wallet (refunds from cancelled orders). Admins do not shop, so they have none.
[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Wallet")]
public class WalletController : Controller
{
    private readonly IWalletService _wallet;
    public WalletController(IWalletService wallet) => _wallet = wallet;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _wallet.GetAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
}
