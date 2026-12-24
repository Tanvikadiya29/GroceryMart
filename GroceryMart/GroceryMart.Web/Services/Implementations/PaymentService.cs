using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using GroceryMart.Web.Services.Payments;

namespace GroceryMart.Web.Services.Implementations;

public class PaymentService : IPaymentService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;
    private readonly ICustomerOrderService _customerOrders;
    private readonly IPaymentGateway _gateway;
    private readonly IReceiptService _receipts;
    private readonly IEmailService _email;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IOrderRepository orders, IPaymentRepository payments, ICustomerOrderService customerOrders,
                          IPaymentGateway gateway, IReceiptService receipts, IEmailService email, ILogger<PaymentService> logger)
    {
        _orders = orders;
        _payments = payments;
        _customerOrders = customerOrders;
        _gateway = gateway;
        _receipts = receipts;
        _email = email;
        _logger = logger;
    }

    public async Task<PayStartResult> StartAsync(string userId, int orderId)
    {
        var order = await _orders.GetUserDetailsAsync(userId, orderId);       // filtered by userId: other people's orders are invisible
        if (order is null) return new PayStartResult(null, "Order not found.");
        if ((OrderStatus)order.Status != OrderStatus.PaymentInitiated) return new PayStartResult(null, "This order is not waiting for payment.");

        // Stock check BEFORE taking money, so we do not charge for something that has run out.
        var stock = await _payments.GetStockAsync(order.OrderItems.Select(i => i.ProductId));
        foreach (var item in order.OrderItems)
        {
            if (!stock.TryGetValue(item.ProductId, out var s) || !s.Active || s.Stock < item.Quantity)
                return new PayStartResult(null, $"{item.ProductName} is no longer available in the quantity you ordered. Please cancel this order and review your cart.");
        }

        // The wallet already paid part (or all) of the total when the order was placed: the gateway only gets the rest.
        var toPay = order.GrandTotal - order.WalletUsed;
        var model = new PayViewModel
        {
            Order = (await _customerOrders.GetDetailsAsync(userId, orderId))!,
            Provider = _gateway.Provider,
            AmountToPay = toPay
        };
        if (toPay <= 0) return new PayStartResult(model, null);      // wallet-only: no gateway order, no card step

        var amountPaise = (long)Math.Round(toPay * 100m, MidpointRounding.AwayFromZero);   // gateways count in paise
        var gatewayOrder = await _gateway.CreateOrderAsync(order.OrderNumber, amountPaise);
        await _payments.SetGatewayOrderIdAsync(order.Id, gatewayOrder.GatewayOrderId);
        model.GatewayOrderId = gatewayOrder.GatewayOrderId;
        if (_gateway is IFakePaymentSigner fake)
            (model.FakePaymentId, model.FakeSignature) = fake.CreateTestPayment(gatewayOrder.GatewayOrderId);

        return new PayStartResult(model, null);
    }

    public async Task<ServiceResult> ConfirmAsync(string userId, int orderId, string gatewayOrderId, string paymentId, string signature)
    {
        var order = await _orders.GetUserDetailsAsync(userId, orderId);
        if (order is null) return new ServiceResult(false, "Order not found.");

        // A refresh or double submit of an already-confirmed payment is simply "success" again.
        if ((OrderStatus)order.Status != OrderStatus.PaymentInitiated)
            return order.RazorpayPaymentId == paymentId && order.Status != (int)OrderStatus.Cancelled
                ? new ServiceResult(true)
                : new ServiceResult(false, "This order is not waiting for payment.");

        if (order.GrandTotal - order.WalletUsed <= 0)
            return new ServiceResult(false, "This order was paid from your wallet. Use Confirm order.");

        if (string.IsNullOrEmpty(order.RazorpayOrderId) || order.RazorpayOrderId != gatewayOrderId)
            return new ServiceResult(false, "Payment does not match this order.");

        // THE security check: only the gateway (which knows the secret) can produce a matching signature.
        if (!_gateway.VerifySignature(gatewayOrderId, paymentId, signature))
        {
            _logger.LogWarning("Payment signature mismatch for order {OrderNumber}", order.OrderNumber);
            return new ServiceResult(false, "Payment could not be verified.");
        }

        var result = await _payments.MarkPaidAsync(order.Id, userId, paymentId, signature);
        if (!result.Succeeded) return new ServiceResult(false, result.Error);

        await AfterPaidAsync(userId, order.Id, order.OrderNumber);
        return new ServiceResult(true);
    }

    public async Task<ServiceResult> ConfirmWalletOnlyAsync(string userId, int orderId)
    {
        var order = await _orders.GetUserDetailsAsync(userId, orderId);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if ((OrderStatus)order.Status != OrderStatus.PaymentInitiated)
            return order.Status != (int)OrderStatus.Cancelled && order.RazorpayPaymentId == $"WALLET-{order.OrderNumber}"
                ? new ServiceResult(true)                                   // double click on an order already confirmed
                : new ServiceResult(false, "This order is not waiting for payment.");

        // Server-side proof that no money is left to collect: the wallet debit stored on the order covers the whole total.
        if (order.GrandTotal - order.WalletUsed > 0)
            return new ServiceResult(false, "Your wallet did not cover the full amount. Please pay the remaining amount.");

        var result = await _payments.MarkPaidAsync(order.Id, userId, $"WALLET-{order.OrderNumber}", "wallet");
        if (!result.Succeeded) return new ServiceResult(false, result.Error);

        await AfterPaidAsync(userId, order.Id, order.OrderNumber);
        return new ServiceResult(true);
    }

    // Receipt + confirmation e-mail, shared by the gateway path and the wallet-only path.
    private async Task AfterPaidAsync(string userId, int orderId, string orderNumber)
    {
        // The receipt is a bonus: if the PDF fails, the payment is still valid and it is regenerated on download.
        ReceiptFile? receipt = null;
        try { receipt = await _receipts.GetOrCreateAsync(userId, orderId); }
        catch (Exception ex) { _logger.LogError(ex, "Receipt generation failed for order {OrderNumber}", orderNumber); }

        // Confirmation e-mail with the invoice attached, sent in the background ("_ =" = do not wait for it).
        var details = await _customerOrders.GetDetailsAsync(userId, orderId);
        if (details is not null && !string.IsNullOrEmpty(details.CustomerEmail))
            _ = _email.SendOrderReceiptEmailAsync(details.CustomerEmail, details, receipt?.FullPath);
    }

    public Task<bool> CancelAsync(string userId, int orderId) => _payments.CancelPendingAsync(orderId, userId);
}
