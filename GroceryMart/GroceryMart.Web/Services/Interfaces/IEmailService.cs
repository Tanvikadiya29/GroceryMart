using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

// All e-mail the shop sends goes through here. None of these methods ever throw: a mail problem is logged,
// but it must never break a payment or a sign-up. (Password reset is planned for later.)
public interface IEmailService
{
    Task SendWelcomeEmailAsync(string toEmail, string fullName);

    // pdfPath may be null (for example if the PDF could not be created); the email is still sent, without attachment.
    Task SendOrderReceiptEmailAsync(string toEmail, OrderDetailsViewModel order, string? pdfPath);
}
