using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Orders")]
public class MyOrdersController : Controller
{
    private const int PageSize = 10;
    private readonly ICustomerOrderService _orders;
    private readonly IPaymentService _payment;
    private readonly IReceiptService _receipts;

    public MyOrdersController(ICustomerOrderService orders, IPaymentService payment, IReceiptService receipts)
    {
        _orders = orders;
        _payment = payment;
        _receipts = receipts;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1) => View(await _orders.GetListAsync(UserId, page, PageSize));

    // Somebody else's order id gives 404, exactly like an id that does not exist.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _orders.GetDetailsAsync(UserId, id);
        return model is null ? NotFound() : View(model);
    }

    // The PDF is served from private storage, and only to the customer who owns the paid order.
    [HttpGet("{id:int}/Receipt")]
    public async Task<IActionResult> Receipt(int id)
    {
        var file = await _receipts.GetOrCreateAsync(UserId, id);
        return file is null ? NotFound() : PhysicalFile(file.FullPath, "application/pdf", file.DownloadName);
    }

    [HttpPost("{id:int}/Cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var ok = await _payment.CancelAsync(UserId, id);
        TempData["Toast"] = ok ? "Order cancelled." : "Only an order that is waiting for payment can be cancelled.";
        TempData["ToastType"] = ok ? "success" : "warning";
        return RedirectToAction(nameof(Details), new { id });
    }
}
