using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GroceryMart.Web.Controllers;

// The delivery agent's whole world: see MY shipped orders and mark them delivered. Nothing else.
// There is deliberately no cancel, no payment and no price anywhere in these pages.
[Authorize(Roles = AppRoles.DeliveryAgent)]
[Route("Agent")]
public class AgentDeliveryController : Controller
{
    private readonly IDeliveryService _delivery;
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;

    public AgentDeliveryController(IDeliveryService delivery, UserManager<AppUser> users, SignInManager<AppUser> signIn)
    {
        _delivery = delivery;
        _users = users;
        _signIn = signIn;
    }

    private string AgentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Runs before every action: a deactivated agent is signed out, and an agent who still has the admin's
    // temporary password can only reach the "choose a new password" page.
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            await _signIn.SignOutAsync();
            context.Result = RedirectToAction("Login", "Account");
            return;
        }
        var action = context.ActionDescriptor.RouteValues["action"];
        if (user.MustChangePassword && action != nameof(Password))
        {
            context.Result = RedirectToAction(nameof(Password));
            return;
        }
        await next();
    }

    [HttpGet("Deliveries")]
    public async Task<IActionResult> Index(bool delivered = false) =>
        View(await _delivery.GetMyDeliveriesAsync(AgentId, delivered));

    [HttpGet("Deliveries/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _delivery.GetMyDeliveryAsync(AgentId, id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost("Deliveries/{id:int}/Delivered"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delivered(int id)
    {
        var result = await _delivery.MarkDeliveredAsync(AgentId, id);
        TempData["Toast"] = result.Succeeded ? "Marked as delivered. Thank you!" : result.Error;
        TempData["ToastType"] = result.Succeeded ? "success" : "error";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Password")]
    public IActionResult Password() => View(new AgentPasswordViewModel());

    [HttpPost("Password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(AgentPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = (await _users.GetUserAsync(User))!;
        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }
        user.MustChangePassword = false;
        await _users.UpdateAsync(user);
        await _signIn.RefreshSignInAsync(user);
        TempData["Toast"] = "Password changed.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index));
    }
}
