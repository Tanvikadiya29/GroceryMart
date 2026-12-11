using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Products")]
public class AdminProductController : Controller
{
    private const int PageSize = 12;
    private readonly IAdminProductService _products;

    public AdminProductController(IAdminProductService products) => _products = products;

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1) => View(await _products.GetPageAsync(page, PageSize));

    [HttpGet("Create")]
    public async Task<IActionResult> Create() => View("Form", await _products.GetFormAsync(null));

    [HttpPost("Create"), ValidateAntiForgeryToken, RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (!ModelState.IsValid) return await ShowFormAgainAsync(model);

        var result = await _products.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Image), result.Error ?? "Could not save the product.");
            return await ShowFormAgainAsync(model);
        }

        Toast($"Product \"{model.Name.Trim()}\" created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _products.GetFormAsync(id);
        return model is null ? NotFound() : View("Form", model);
    }

    // [RequestSizeLimit] stops absurdly large uploads before they are read; the 2 MB rule is checked in ImageService.
    [HttpPost("Edit/{id:int}"), ValidateAntiForgeryToken, RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid) return await ShowFormAgainAsync(model);

        var result = await _products.UpdateAsync(model);
        if (!result.Succeeded)
        {
            if (result.Error == "Product not found.") return NotFound();
            ModelState.AddModelError(nameof(model.Image), result.Error ?? "Could not save the product.");
            return await ShowFormAgainAsync(model);
        }

        Toast($"Product \"{model.Name.Trim()}\" updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Toggle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, int page = 1)
    {
        var isActive = await _products.ToggleActiveAsync(id);
        if (isActive is null) return NotFound();

        Toast(isActive.Value ? "Product is now visible." : "Product hidden from the shop.");
        return RedirectToAction(nameof(Index), new { page });
    }

    private async Task<IActionResult> ShowFormAgainAsync(ProductFormViewModel model)
    {
        await _products.PrepareFormAsync(model);   // dropdown data is not posted back, so reload it
        return View("Form", model);
    }

    private void Toast(string message, string type = "success")
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = type;
    }
}
