using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

// All e-mail the shop sends goes through here. The welcome and receipt mails never throw: a mail problem is logged,
// but it must never break a payment or a sign-up. (Password reset is planned for later.)
public interface IEmailService
{
    Task SendWelcomeEmailAsync(string toEmail, string fullName);

    // pdfPath may be null (for example if the PDF could not be created); the email is still sent, without attachment.
    Task SendOrderReceiptEmailAsync(string toEmail, OrderDetailsViewModel order, string? pdfPath);

    // One-time code. Unlike the mails above this one is awaited and returns false when it could not be sent,
    // because the user is sitting on the page waiting for it.
    Task<bool> SendOtpEmailAsync(string toEmail, string fullName, string code, string reason, int validMinutes);

    // Security notice to the OLD address after the e-mail was changed. Fire-and-forget like the others.
    Task SendEmailChangedNoticeAsync(string oldEmail, string fullName, string newEmail);

    // Store cancelled the order. refunded > 0 means the money was added to the customer's wallet. Fire-and-forget.
    Task SendOrderCancelledEmailAsync(string toEmail, string fullName, string orderNumber, string? reason, decimal refunded);

    // The delivery agent marked the order delivered. Fire-and-forget.
    Task SendOrderDeliveredEmailAsync(string toEmail, string fullName, string orderNumber, string? agentName);
}
