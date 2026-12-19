namespace GroceryMart.Web.Repositories.Interfaces;

public record MarkPaidResult(bool Succeeded, string? Error = null);

public interface IPaymentRepository
{
    // Current stock for these products: productId -> (name, stockQty, isActive).
    Task<Dictionary<int, (string Name, int Stock, bool Active)>> GetStockAsync(IEnumerable<int> productIds);

    Task SetGatewayOrderIdAsync(int orderId, string gatewayOrderId);

    // ONE database transaction: take the stock, mark the order Paid, empty the customer's cart.
    // Either all of it happens or none of it does.
    Task<MarkPaidResult> MarkPaidAsync(int orderId, string userId, string gatewayPaymentId, string signature);

    Task<bool> CancelPendingAsync(int orderId, string userId);
    Task SetReceiptPathAsync(int orderId, string relativePath);
}
