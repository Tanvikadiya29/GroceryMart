namespace GroceryMart.Web.Models.ViewModels;

// Everything the payment page needs.
public class PayViewModel
{
    public OrderDetailsViewModel Order { get; set; } = new();
    public string Provider { get; set; } = string.Empty;           // "Fake" now, "Razorpay" later
    public string GatewayOrderId { get; set; } = string.Empty;

    // The gateway is asked for only the part the wallet did not cover. 0 = the wallet paid everything (no gateway step).
    public decimal AmountToPay { get; set; }
    public bool WalletOnly => AmountToPay <= 0;

    // Only filled by the fake gateway, so its test page can pretend a customer paid.
    public string? FakePaymentId { get; set; }
    public string? FakeSignature { get; set; }
}
