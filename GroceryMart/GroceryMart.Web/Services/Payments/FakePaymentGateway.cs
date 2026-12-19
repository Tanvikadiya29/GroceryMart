using System.Security.Cryptography;
using System.Text;

namespace GroceryMart.Web.Services.Payments;

// A stand-in for Razorpay for DEVELOPMENT ONLY. It signs payments exactly the way Razorpay does (HMAC-SHA256 over
// "orderId|paymentId"), so the verification code we write now is the same code that will run with the real gateway.
public class FakePaymentGateway : IPaymentGateway, IFakePaymentSigner
{
    private readonly byte[] _secret;

    public FakePaymentGateway(IConfiguration config) =>
        _secret = Encoding.UTF8.GetBytes(config["Payment:FakeSecret"] ?? "fake-gateway-dev-secret-not-for-production");

    public string Provider => "Fake";

    public Task<GatewayOrder> CreateOrderAsync(string receipt, long amountPaise) =>
        Task.FromResult(new GatewayOrder("fake_order_" + Guid.NewGuid().ToString("N")[..16]));

    public bool VerifySignature(string gatewayOrderId, string paymentId, string signature)
    {
        var expected = Sign(gatewayOrderId, paymentId);
        // Constant-time comparison, so response timing cannot be used to guess a signature byte by byte.
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature ?? ""));
    }

    public (string PaymentId, string Signature) CreateTestPayment(string gatewayOrderId)
    {
        var paymentId = "fake_pay_" + Guid.NewGuid().ToString("N")[..14];
        return (paymentId, Sign(gatewayOrderId, paymentId));
    }

    private string Sign(string orderId, string paymentId)
    {
        using var hmac = new HMACSHA256(_secret);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{orderId}|{paymentId}"))).ToLowerInvariant();
    }
}
