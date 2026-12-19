using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GroceryMart.Web.Controllers;

// Saved delivery addresses. Customers only (admins do not order). Every call is scoped to the signed-in user's id,
// so another user's address id behaves exactly like one that does not exist (404).
[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Profile/Addresses")]
public class AddressController : Controller
{
    private readonly IAddressService _addresses;
    public AddressController(IAddressService addresses) => _addresses = addresses;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _addresses.ListAsync(UserId));

    [HttpGet("Add")]
    public async Task<IActionResult> Add() => View("Form", await _addresses.GetFormAsync(UserId, null));

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var form = await _addresses.GetFormAsync(UserId, id);
        return form is null ? NotFound() : View("Form", form);
    }

    [HttpPost("Save"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(AddressFormViewModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _addresses.SaveAsync(UserId, form);
            if (result.Succeeded)
            {
                TempData["Toast"] = form.Id == 0 ? "Address saved." : "Address updated.";
                TempData["ToastType"] = "success";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        // Re-show the form: recompute which of Home/Work are taken (these flags are never posted).
        var fresh = await _addresses.GetFormAsync(UserId, form.Id == 0 ? null : form.Id);
        if (fresh is null && form.Id != 0) return NotFound();
        form.HasHome = fresh?.HasHome ?? false;
        form.HasWork = fresh?.HasWork ?? false;
        return View("Form", form);
    }

    [HttpPost("Delete/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _addresses.DeleteAsync(UserId, id)) return NotFound();
        TempData["Toast"] = "Address deleted.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index));
    }
}
