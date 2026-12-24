using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly ICartService _cart;
    private readonly ICartOwnerAccessor _cartOwner;
    private readonly IEmailService _email;

    public AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn, ICartService cart, ICartOwnerAccessor cartOwner, IEmailService email)
    {
        _users = users;
        _signIn = signIn;
        _cart = cart;
        _cartOwner = cartOwner;
        _email = email;
    }

    // GET shows the empty form, POST handles the submit. Same URL, two actions.
    // Someone who is already signed in has no reason to see Register or Login:
    // admins go to the admin panel, customers to the shop.
    private IActionResult? RedirectIfSignedIn()
    {
        if (User.Identity?.IsAuthenticated != true) return null;
        if (User.IsInRole(AppRoles.DeliveryAgent)) return RedirectToAction("Index", "AgentDelivery");
        return User.IsInRole(AppRoles.Admin)
            ? RedirectToAction("Index", "AdminDashboard")
            : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register() => RedirectIfSignedIn() ?? View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]   // the token proves the POST came from our own form
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (RedirectIfSignedIn() is { } signedIn) return signedIn;
        if (!ModelState.IsValid) return View(model);

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim()
        };

        var result = await _users.CreateAsync(user, model.Password);   // hashes the password
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _users.AddToRoleAsync(user, AppRoles.Customer);
        await _signIn.SignInAsync(user, isPersistent: false);          // auto-login after sign-up
        await MergeGuestCartAsync(user.Id);                            // items added before signing up are kept

        // Sent in the background (the discard "_ =" means: do not wait). A mail problem can never break sign-up.
        _ = _email.SendWelcomeEmailAsync(user.Email!, user.FullName);

        TempData["Toast"] = $"Welcome, {user.FullName}!";
        TempData["ToastType"] = "success";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        RedirectIfSignedIn() ?? View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (RedirectIfSignedIn() is { } signedIn) return signedIn;
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        // Same message for "no such user" and "wrong password" so attackers cannot probe for emails.
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Try again in a few minutes.");
            return View(model);
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Admins do not shop, so only customers get the guest cart merged in.
        var isAgent = await _users.IsInRoleAsync(user, AppRoles.DeliveryAgent);
        if (!isAgent && !await _users.IsInRoleAsync(user, AppRoles.Admin)) await MergeGuestCartAsync(user.Id);

        TempData["Toast"] = "Logged in.";
        TempData["ToastType"] = "success";

        // Only follow returnUrl if it is a local path; otherwise it is an open-redirect hole.
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);
        // Admins go to the admin panel, delivery agents to their deliveries, customers to the shop.
        if (isAgent) return RedirectToAction("Index", "AgentDelivery");
        if (await _users.IsInRoleAsync(user, AppRoles.Admin))
            return RedirectToAction("Index", "AdminDashboard");
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        TempData["Toast"] = "Logged out.";
        TempData["ToastType"] = "success";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    // The guest cart (found through the guest cookie) joins the customer's own cart, then the cookie is dropped.
    private async Task MergeGuestCartAsync(string userId)
    {
        var guestId = _cartOwner.GetGuestId();
        if (guestId is null) return;
        await _cart.MergeGuestCartAsync(guestId, userId);
        _cartOwner.ForgetGuest();
    }
}
