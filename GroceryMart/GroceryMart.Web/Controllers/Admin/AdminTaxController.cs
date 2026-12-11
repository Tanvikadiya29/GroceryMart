using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Tax")]
public class AdminTaxController : Controller
{
    private readonly IAdminTaxService _taxes;

    public AdminTaxController(IAdminTaxService taxes) => _taxes = taxes;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _taxes.GetAllAsync());

    [HttpGet("Create")]
    public async Task<IActionResult> Create() => View("Form", await _taxes.GetFormAsync(null));

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaxFormViewModel model)
    {
        if (!ModelState.IsValid) return await ShowFormAgainAsync(model);

        await _taxes.CreateAsync(model);
        Toast($"Tax \"{model.Name.Trim()}\" created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _taxes.GetFormAsync(id);
        return model is null ? NotFound() : View("Form", model);
    }

    [HttpPost("Edit/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaxFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid) return await ShowFormAgainAsync(model);

        var result = await _taxes.UpdateAsync(model);
        if (!result.Succeeded) return NotFound();

        Toast($"Tax \"{model.Name.Trim()}\" updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Toggle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var isActive = await _taxes.ToggleActiveAsync(id);
        if (isActive is null) return NotFound();

        Toast(isActive.Value ? "Tax is now active." : "Tax switched off.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _taxes.DeleteAsync(id)) return NotFound();

        Toast("Tax deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ShowFormAgainAsync(TaxFormViewModel model)
    {
        await _taxes.PrepareFormAsync(model);
        return View("Form", model);
    }

    private void Toast(string message)
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = "success";
    }
}
