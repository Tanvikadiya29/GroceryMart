using System.Security.Claims;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

[Authorize]
[Authorize(Policy = AppPolicies.NotAdmin)]
[Route("Payment")]
public class PaymentController : Controller
{
    private readonly IPaymentService _payment;
    private readonly ICustomerOrderService _orders;

    public PaymentController(IPaymentService payment, ICustomerOrderService orders)
    {
        _payment = payment;
        _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // The payment page. The gateway is asked to prepare a payment each time this opens.
    [HttpGet("Pay/{orderId:int}")]
    public async Task<IActionResult> Pay(int orderId)
    {
        var result = await _payment.StartAsync(UserId, orderId);
        if (result.Model is null)
        {
            Toast(result.Error!, "error");
            return RedirectToAction("Details", "MyOrders", new { id = orderId });
        }
        return View(result.Model);
    }

    // The browser sends back what the gateway reported. Nothing here is trusted until the signature checks out.
    [HttpPost("Verify"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int orderId, string gatewayOrderId, string paymentId, string signature)
    {
        var result = await _payment.ConfirmAsync(UserId, orderId, gatewayOrderId, paymentId, signature);
        if (!result.Succeeded)
        {
            Toast(result.Error ?? "Payment failed.", "error");
            return RedirectToAction(nameof(Failed), new { orderId });
        }
        return RedirectToAction(nameof(Success), new { orderId });
    }

    // The wallet covered the whole order: no gateway, just confirm.
    [HttpPost("PayWithWallet"), ValidateAntiForgeryToken]
    public async Task<IActionResult> PayWithWallet(int orderId)
    {
        var result = await _payment.ConfirmWalletOnlyAsync(UserId, orderId);
        if (!result.Succeeded)
        {
            Toast(result.Error ?? "Could not confirm the order.", "error");
            return RedirectToAction("Details", "MyOrders", new { id = orderId });
        }
        return RedirectToAction(nameof(Success), new { orderId });
    }

    [HttpGet("Success/{orderId:int}")]
    public async Task<IActionResult> Success(int orderId)
    {
        var order = await _orders.GetDetailsAsync(UserId, orderId);
        if (order is null) return NotFound();
        // Only a genuinely paid order gets the success page (typing the URL for an unpaid order does nothing).
        if (order.Status is OrderStatus.PaymentInitiated or OrderStatus.Cancelled)
            return RedirectToAction("Details", "MyOrders", new { id = orderId });
        return View(order);
    }

    [HttpPost("Failed"), ValidateAntiForgeryToken]
    public IActionResult ReportFailure(int orderId) => RedirectToAction(nameof(Failed), new { orderId });

    [HttpGet("Failed/{orderId:int}")]
    public async Task<IActionResult> Failed(int orderId)
    {
        var order = await _orders.GetDetailsAsync(UserId, orderId);
        return order is null ? NotFound() : View(order);
    }

    private void Toast(string message, string type)
    {
        TempData["Toast"] = message;
        TempData["ToastType"] = type;
    }
}
