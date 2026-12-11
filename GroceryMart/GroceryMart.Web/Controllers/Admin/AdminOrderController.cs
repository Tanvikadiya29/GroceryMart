using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Orders")]
public class AdminOrderController : Controller
{
    private const int PageSize = 12;
    private readonly IAdminOrderService _orders;

    public AdminOrderController(IAdminOrderService orders) => _orders = orders;

    // /Admin/Orders?status=Shipped&from=2026-12-01&to=2026-12-31&page=2
    // MVC converts the query string to OrderStatus? and DateOnly? by itself; bad values become null.
    [HttpGet("")]
    public async Task<IActionResult> Index(OrderStatus? status, DateOnly? from, DateOnly? to, int page = 1)
        => View(await _orders.GetListAsync(status, from, to, page, PageSize));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _orders.GetDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost("{id:int}/Status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
    {
        var result = await _orders.UpdateStatusAsync(id, newStatus);
        if (result.Error == "Order not found.") return NotFound();

        TempData["Toast"] = result.Succeeded ? $"Order marked as {newStatus.Label().ToLower()}." : result.Error;
        TempData["ToastType"] = result.Succeeded ? "success" : "error";
        return RedirectToAction(nameof(Details), new { id });
    }
}
