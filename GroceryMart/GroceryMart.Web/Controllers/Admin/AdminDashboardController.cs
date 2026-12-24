using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Dashboard")]
public class AdminDashboardController : Controller
{
    private readonly IDashboardService _dashboard;
    public AdminDashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    // range = 7 | 30 | 90 | custom (custom uses from/to, as yyyy-MM-dd)
    [HttpGet("")]
    public async Task<IActionResult> Index(string? range, DateOnly? from, DateOnly? to) =>
        View(await _dashboard.GetAsync(range, from, to));
}
