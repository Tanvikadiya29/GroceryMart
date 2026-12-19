namespace GroceryMart.Web.Services.Payments;

public record GatewayOrder(string GatewayOrderId);

// The rest of the app talks to this interface only. Today the implementation is FakePaymentGateway (local testing);
// later a RazorpayGateway implements the same three members and ONE line in Program.cs switches to it.
public interface IPaymentGateway
{
    string Provider { get; }                                                         // "Fake" or "Razorpay"

    // Ask the gateway to prepare a payment for this amount (in paise: Rs 733.40 = 73340).
    Task<GatewayOrder> CreateOrderAsync(string receipt, long amountPaise);

    // Is this payment result genuine? Razorpay's rule: HMAC-SHA256 of "orderId|paymentId" with the secret key.
    bool VerifySignature(string gatewayOrderId, string paymentId, string signature);
}

// Only the fake gateway implements this: it can invent a "successful payment" for its own test page.
public interface IFakePaymentSigner
{
    (string PaymentId, string Signature) CreateTestPayment(string gatewayOrderId);
}
