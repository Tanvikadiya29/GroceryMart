using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

// [Authorize(Roles = ...)] on the class protects every action: guests are sent to login,
// signed-in customers get "Access denied".
[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Categories")]
public class AdminCategoryController : Controller
{
    private readonly IAdminCategoryService _categories;

    public AdminCategoryController(IAdminCategoryService categories) => _categories = categories;

    // Typing just /Admin lands on the category list (the dashboard comes in a later step).
    [HttpGet("/Admin")]
    public IActionResult Home() => RedirectToAction(nameof(Index));

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _categories.GetAllAsync());

    [HttpGet("Create")]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        await _categories.CreateAsync(model);
        Toast($"Category \"{model.Name.Trim()}\" created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _categories.GetForEditAsync(id);
        return model is null ? NotFound() : View("Form", model);
    }

    [HttpPost("Edit/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        model.Id = id;   // the id in the URL wins over anything posted in the form
        if (!ModelState.IsValid) return View("Form", model);

        var result = await _categories.UpdateAsync(model);
        if (!result.Succeeded) return NotFound();

        Toast($"Category \"{model.Name.Trim()}\" updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Toggle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var isActive = await _categories.ToggleActiveAsync(id);
        if (isActive is null) return NotFound();

        Toast(isActive.Value ? "Category is now visible." : "Category hidden from the shop.");
        return RedirectToAction(nameof(Index));
    }

    private void Toast(string message, string type = "success")
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = type;
    }
}
