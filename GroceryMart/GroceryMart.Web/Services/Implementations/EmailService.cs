using System.Net;
using System.Text;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace GroceryMart.Web.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, IHostEnvironment env, ILogger<EmailService> logger)
    {
        _config = config;
        _env = env;
        _logger = logger;
    }

    // ---------- the two emails ----------

    public Task SendWelcomeEmailAsync(string toEmail, string fullName) =>
        SafeSendAsync(toEmail, "Welcome to GroceryMart", "WelcomeEmail", new Dictionary<string, string>
        {
            ["Name"] = fullName,
            ["SiteUrl"] = BaseUrl,
            ["Year"] = DateTime.UtcNow.Year.ToString()
        }, plainText: $"Welcome aboard, {fullName}!\n\nYour GroceryMart account is ready. Start shopping: {BaseUrl}\n", pdfPath: null);

    public Task SendOrderReceiptEmailAsync(string toEmail, OrderDetailsViewModel o, string? pdfPath)
    {
        var rows = new StringBuilder();
        foreach (var i in o.Items)
            rows.Append($"<tr><td style=\"padding:8px;border-bottom:1px solid #e5e7eb\">{E(i.ProductName)} ({E(i.Unit)})</td>" +
                        $"<td style=\"padding:8px;border-bottom:1px solid #e5e7eb;text-align:center\">{i.Quantity}</td>" +
                        $"<td style=\"padding:8px;border-bottom:1px solid #e5e7eb;text-align:right\">{Rs(i.UnitPrice)}</td>" +
                        $"<td style=\"padding:8px;border-bottom:1px solid #e5e7eb;text-align:right\">{Rs(i.LineTotal)}</td></tr>");

        var totals = new StringBuilder();
        totals.Append(TotalRow("Subtotal", Rs(o.SubTotal), bold: false));
        foreach (var t in o.Taxes) totals.Append(TotalRow(t.Name, Rs(t.Amount), bold: false));
        totals.Append(TotalRow("Grand total", Rs(o.GrandTotal), bold: true));
        if (o.WalletUsed > 0)
        {
            totals.Append(TotalRow("Paid from wallet", "-" + Rs(o.WalletUsed), bold: false));
            totals.Append(TotalRow("Paid by card", Rs(o.PaidByCard), bold: false));
        }

        var text = new StringBuilder($"Your order {o.OrderNumber} is confirmed.\n\n");
        foreach (var i in o.Items) text.AppendLine($"{i.ProductName} ({i.Unit}) x {i.Quantity} = Rs {i.LineTotal:N2}");
        text.AppendLine($"\nOrder total: Rs {o.GrandTotal:N2}" + (o.WalletUsed > 0 ? $" (wallet Rs {o.WalletUsed:N2}, card Rs {o.PaidByCard:N2})" : "") + $"\nShipping to: {o.ShippingAddress}, {o.ShippingCity} - {o.ShippingPincode}");

        return SafeSendAsync(toEmail, $"Your GroceryMart order {o.OrderNumber} is confirmed", "OrderReceiptEmail", new Dictionary<string, string>
        {
            ["Name"] = o.CustomerName,
            ["OrderNumber"] = o.OrderNumber,
            ["Date"] = o.PlacedAt.ToString("dd MMM yyyy"),
            ["ShipTo"] = $"{o.ShippingAddress}, {o.ShippingCity} - {o.ShippingPincode}",
            ["ItemsHtml"] = rows.ToString(),          // keys ending in "Html" are inserted as they are (built above from encoded values)
            ["TotalsHtml"] = totals.ToString(),
            ["AttachmentNote"] = pdfPath is null ? "You can download your invoice from My orders on our website." : "Your tax invoice (PDF) is attached to this email.",
            ["Year"] = DateTime.UtcNow.Year.ToString()
        }, text.ToString(), pdfPath);
    }

    public Task<bool> SendOtpEmailAsync(string toEmail, string fullName, string code, string reason, int validMinutes) =>
        SafeSendAsync(toEmail, "Your GroceryMart security code", "OtpEmail", new Dictionary<string, string>
        {
            ["Name"] = fullName,
            ["Reason"] = reason,
            ["Code"] = code,
            ["Minutes"] = validMinutes.ToString(),
            ["Year"] = DateTime.UtcNow.Year.ToString()
        }, plainText: $"Hi {fullName},\n\n{reason}\n\nYour code: {code}\nIt expires in {validMinutes} minutes. Never share it with anyone.\n", pdfPath: null);

    public Task SendEmailChangedNoticeAsync(string oldEmail, string fullName, string newEmail) =>
        SafeSendAsync(oldEmail, "Your GroceryMart email address was changed", "EmailChangedEmail", new Dictionary<string, string>
        {
            ["Name"] = fullName,
            ["NewEmail"] = newEmail,
            ["Year"] = DateTime.UtcNow.Year.ToString()
        }, plainText: $"Hi {fullName},\n\nThe email address on your GroceryMart account was changed to {newEmail}. If this was not you, please contact us immediately.\n", pdfPath: null);

    public Task SendOrderCancelledEmailAsync(string toEmail, string fullName, string orderNumber, string? reason, decimal refunded)
    {
        var reasonText = string.IsNullOrWhiteSpace(reason) ? "The store was unable to fulfil it." : reason;
        var refundText = refunded > 0
            ? $"Rs {refunded:N2} has been added to your GroceryMart wallet."
            : "You had not paid for this order, so nothing was charged.";
        return SafeSendAsync(toEmail, $"Your GroceryMart order {orderNumber} was cancelled", "OrderCancelledEmail", new Dictionary<string, string>
        {
            ["Name"] = fullName, ["OrderNumber"] = orderNumber, ["Reason"] = reasonText, ["Refund"] = refundText,
            ["Year"] = DateTime.UtcNow.Year.ToString()
        }, plainText: $"Hi {fullName},\n\nYour order {orderNumber} was cancelled.\nReason: {reasonText}\n{refundText}\n", pdfPath: null);
    }

    public Task SendOrderDeliveredEmailAsync(string toEmail, string fullName, string orderNumber, string? agentName)
    {
        var by = string.IsNullOrWhiteSpace(agentName) ? "" : $" by {agentName}";
        return SafeSendAsync(toEmail, $"Your GroceryMart order {orderNumber} was delivered", "OrderDeliveredEmail", new Dictionary<string, string>
        {
            ["Name"] = fullName, ["OrderNumber"] = orderNumber, ["Agent"] = by, ["Year"] = DateTime.UtcNow.Year.ToString()
        }, plainText: $"Hi {fullName},\n\nYour order {orderNumber} was delivered{by}.\nYou can rate it from My orders.\n", pdfPath: null);
    }

    // ---------- plumbing ----------

    private string BaseUrl => (_config["App:BaseUrl"] ?? "").TrimEnd('/');

    private static string E(string s) => WebUtility.HtmlEncode(s);
    private static string Rs(decimal v) => "&#8377;" + v.ToString("N2");

    private static string TotalRow(string label, string value, bool bold) =>
        $"<tr><td style=\"padding:4px 8px;{(bold ? "font-weight:bold;font-size:16px;border-top:2px solid #2a6444;" : "")}\">{E(label)}</td>" +
        $"<td style=\"padding:4px 8px;text-align:right;{(bold ? "font-weight:bold;font-size:16px;border-top:2px solid #2a6444;" : "")}\">{value}</td></tr>";

    // Fills {{Key}} in the template. Values are HTML-encoded (so a customer name like <script> is harmless),
    // except keys ending in "Html", which the code above has already built from encoded pieces.
    private string Render(string template, Dictionary<string, string> values)
    {
        var html = File.ReadAllText(Path.Combine(_env.ContentRootPath, "EmailTemplates", template + ".html"));
        foreach (var (key, value) in values)
            html = html.Replace("{{" + key + "}}", key.EndsWith("Html") ? value : E(value));
        return html;
    }

    private async Task<bool> SafeSendAsync(string to, string subject, string template, Dictionary<string, string> values, string plainText, string? pdfPath)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_config["Email:FromName"] ?? "GroceryMart", _config["Email:FromAddress"] ?? "noreply@grocerymart.com"));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var body = new BodyBuilder { HtmlBody = Render(template, values), TextBody = plainText };   // HTML plus a plain-text fallback
            if (pdfPath is not null && File.Exists(pdfPath)) body.Attachments.Add(pdfPath);
            message.Body = body.ToMessageBody();

            if (UseOutbox())
            {
                // Development without SMTP: save the email as a .eml file you can double-click to read.
                var dir = Path.Combine(_env.ContentRootPath, "App_Data", "outbox");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{template}.eml");
                await using var stream = File.Create(file);
                await message.WriteToAsync(stream);
                _logger.LogInformation("Email saved to outbox: {File}", file);
                return true;
            }

            var host = _config["Email:Host"] ?? "";
            var port = _config.GetValue("Email:Port", 587);
            var security = !_config.GetValue("Email:UseSsl", true) ? SecureSocketOptions.None
                         : port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

            // Troubleshooting aid: set Email:LogProtocol=true to record the SMTP conversation in App_Data/smtp-protocol.log.
            // Passwords are blanked out in that log (RedactSecrets), but delete the file when you are done anyway.
            IProtocolLogger? logger = null;
            if (_config.GetValue<bool>("Email:LogProtocol"))
            {
                Directory.CreateDirectory(Path.Combine(_env.ContentRootPath, "App_Data"));
                var protocolFile = File.Create(Path.Combine(_env.ContentRootPath, "App_Data", "smtp-protocol.log"));
                logger = new ProtocolLogger(protocolFile) { RedactSecrets = true };   // the client closes the file when it is disposed
            }
            using var client = logger is null ? new SmtpClient { Timeout = 15000 } : new SmtpClient(logger) { Timeout = 15000 };

            await client.ConnectAsync(host, port, security);
            await client.AuthenticateAsync(_config["Email:Username"], _config["Email:Password"]);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
            _logger.LogInformation("Email '{Subject}' sent", subject);
            return true;
        }
        catch (Exception ex)
        {
            // Never let an email problem reach the customer or break the payment/sign-up that triggered it.
            _logger.LogError(ex, "Could not send email '{Subject}'", subject);
            return false;
        }
    }

    // Outbox when forced by Email:UseOutbox, or (in Development only) when no SMTP password is configured yet.
    private bool UseOutbox()
    {
        if (_config.GetValue<bool>("Email:UseOutbox")) return true;
        if (!string.IsNullOrWhiteSpace(_config["Email:Password"])) return false;

        if (_env.IsDevelopment()) return true;
        throw new InvalidOperationException("Email:Password is not configured.");   // caught above, logged, email skipped
    }
}
