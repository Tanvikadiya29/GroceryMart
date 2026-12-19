using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public record PayStartResult(PayViewModel? Model, string? Error);
public record ReceiptFile(string FullPath, string DownloadName);

public interface IPaymentService
{
    // Checks the order is the customer's and unpaid, that everything is still in stock, then asks the gateway to prepare a payment.
    Task<PayStartResult> StartAsync(string userId, int orderId);

    // Called when the gateway reports a payment. Verifies the signature, then marks Paid + takes stock + empties the cart.
    Task<ServiceResult> ConfirmAsync(string userId, int orderId, string gatewayOrderId, string paymentId, string signature);

    Task<bool> CancelAsync(string userId, int orderId);
}

public interface IReceiptService
{
    // The PDF for a paid order (created on first request, then reused). Null if the order is not paid or not theirs.
    Task<ReceiptFile?> GetOrCreateAsync(string userId, int orderId);
}
