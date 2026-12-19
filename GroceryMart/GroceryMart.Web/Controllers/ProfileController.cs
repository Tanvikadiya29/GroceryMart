using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

// The signed-in user's own profile. Open to customers AND admins (admins just have no addresses/orders).
// Nothing here ever takes a user id from the URL or the form: it is always the signed-in user.
[Authorize]
[Route("Profile")]
public class ProfileController : Controller
{
    private readonly IProfileService _profile;
    private readonly IOtpService _otp;
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;

    public ProfileController(IProfileService profile, IOtpService otp, UserManager<AppUser> users, SignInManager<AppUser> signIn)
    {
        _profile = profile;
        _otp = otp;
        _users = users;
        _signIn = signIn;
    }

    private string UserId => _users.GetUserId(User)!;

    private static OtpPurpose? ParseKind(string kind) => kind.ToLowerInvariant() switch
    {
        "email" => OtpPurpose.EmailChange,
        "mobile" => OtpPurpose.MobileChange,
        _ => null
    };

    private IActionResult Toast(string message, string type, IActionResult next)
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = type;
        return next;
    }

    // ---------- profile page ----------

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = await _profile.GetAsync(UserId);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProfileEditViewModel form)
    {
        var current = await _profile.GetAsync(UserId);
        if (current is null) return NotFound();

        string? error = null;
        if (ModelState.IsValid)
        {
            var result = await _profile.UpdateAsync(UserId, form);
            if (result.Succeeded)
            {
                // The header shows the name/photo, and the cookie's name claim must stay in step.
                var user = await _users.GetUserAsync(User);
                if (user is not null) await _signIn.RefreshSignInAsync(user);
                return Toast("Profile saved.", "success", RedirectToAction(nameof(Index)));
            }
            error = result.Error;
        }

        // Show the form again with what was typed; the read-only parts come from the database, not the browser.
        form.Email = current.Email;
        form.PhoneNumber = current.PhoneNumber;
        form.ProfilePhoto = current.ProfilePhoto;
        form.IsAdmin = current.IsAdmin;
        if (error is not null) ModelState.AddModelError(string.Empty, error);
        return View("Index", form);
    }

    // ---------- change e-mail / mobile: step 1 (ask for the new value, mail a code) ----------

    [HttpGet("Change/{kind}")]
    public async Task<IActionResult> Change(string kind)
    {
        if (ParseKind(kind) is not { } purpose) return NotFound();
        var user = await _users.GetUserAsync(User);
        if (user is null) return NotFound();
        return View(new ChangeContactViewModel
        {
            Purpose = purpose,
            CurrentValue = purpose == OtpPurpose.EmailChange ? user.Email : user.PhoneNumber
        });
    }

    [HttpPost("Change/{kind}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Change(string kind, ChangeContactViewModel form)
    {
        if (ParseKind(kind) is not { } purpose) return NotFound();
        var user = await _users.GetUserAsync(User);
        if (user is null) return NotFound();

        form.Purpose = purpose;                                   // never trust the posted purpose
        form.CurrentValue = purpose == OtpPurpose.EmailChange ? user.Email : user.PhoneNumber;
        if (!ModelState.IsValid) return View(form);

        var result = await _otp.StartAsync(user, purpose, form.NewValue);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.NewValue), result.Error!);
            return View(form);
        }
        return Toast($"We sent a 6-digit code to {result.SentTo}.", "success", RedirectToAction(nameof(Verify), new { kind }));
    }

    // ---------- step 2 (enter the code) ----------

    [HttpGet("Verify/{kind}")]
    public async Task<IActionResult> Verify(string kind)
    {
        if (ParseKind(kind) is not { } purpose) return NotFound();
        var user = await _users.GetUserAsync(User);
        if (user is null) return NotFound();

        var pending = await _otp.GetPendingAsync(user, purpose);
        if (pending is null) return RedirectToAction(nameof(Change), new { kind });   // nothing to verify (expired or never asked)
        return View(new VerifyOtpViewModel { Purpose = purpose, NewValue = pending.NewValue, SentTo = pending.SentTo });
    }

    [HttpPost("Verify/{kind}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(string kind, VerifyOtpViewModel form)
    {
        if (ParseKind(kind) is not { } purpose) return NotFound();
        var user = await _users.GetUserAsync(User);
        if (user is null) return NotFound();

        var pending = await _otp.GetPendingAsync(user, purpose);
        if (pending is null)
            return Toast("That code has expired. Please start again.", "warning", RedirectToAction(nameof(Change), new { kind }));

        form.Purpose = purpose;
        form.NewValue = pending.NewValue;
        form.SentTo = pending.SentTo;
        if (!ModelState.IsValid) return View(form);

        var verified = await _otp.VerifyAsync(user, purpose, form.Code);
        if (!verified.Succeeded)
        {
            ModelState.AddModelError(nameof(form.Code), verified.Error!);
            form.Code = string.Empty;
            return View(form);
        }

        var applied = purpose == OtpPurpose.EmailChange
            ? await _profile.ApplyEmailChangeAsync(user, verified.NewValue!)
            : await _profile.ApplyMobileChangeAsync(user, verified.NewValue!);
        if (!applied.Succeeded)
            return Toast(applied.Error ?? "We could not save the change.", "error", RedirectToAction(nameof(Index)));

        await _signIn.RefreshSignInAsync(user);   // the login name may have changed with the e-mail
        return Toast(purpose == OtpPurpose.EmailChange ? "Your email address was updated." : "Your mobile number was updated.",
            "success", RedirectToAction(nameof(Index)));
    }

    [HttpPost("Resend/{kind}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Resend(string kind)
    {
        if (ParseKind(kind) is not { } purpose) return NotFound();
        var user = await _users.GetUserAsync(User);
        if (user is null) return NotFound();

        var pending = await _otp.GetPendingAsync(user, purpose);
        if (pending is null) return RedirectToAction(nameof(Change), new { kind });

        var result = await _otp.StartAsync(user, purpose, pending.NewValue);
        return result.Succeeded
            ? Toast($"A new code was sent to {result.SentTo}.", "success", RedirectToAction(nameof(Verify), new { kind }))
            : Toast(result.Error!, "warning", RedirectToAction(nameof(Verify), new { kind }));
    }
}
