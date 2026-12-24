using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Reviews")]
public class AdminReviewController : Controller
{
    private const int PageSize = 12;
    private readonly IReviewService _reviews;
    public AdminReviewController(IReviewService reviews) => _reviews = reviews;

    [HttpGet("")]
    public async Task<IActionResult> Index(string filter = "all", int page = 1) =>
        View(await _reviews.GetAdminListAsync(filter, page, PageSize));

    [HttpPost("{id:int}/Visibility"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Visibility(int id, bool hidden, string filter = "all", int page = 1)
    {
        var ok = await _reviews.SetHiddenAsync(id, hidden);
        if (!ok) return NotFound();
        TempData["Toast"] = hidden ? "Review hidden from the home page." : "Review is visible again.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index), new { filter, page });
    }
}
