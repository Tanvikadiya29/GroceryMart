using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GroceryMart.Web.Services.Implementations;

public class ReceiptService : IReceiptService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;
    private readonly ICustomerOrderService _customerOrders;
    private readonly IWebHostEnvironment _env;

    public ReceiptService(IOrderRepository orders, IPaymentRepository payments, ICustomerOrderService customerOrders, IWebHostEnvironment env)
    {
        _orders = orders;
        _payments = payments;
        _customerOrders = customerOrders;
        _env = env;
    }

    // Receipts hold personal data, so they live in App_Data (NOT wwwroot): nobody can reach them by guessing a URL.
    // They are only served through MyOrders/Receipt, which checks the order belongs to the signed-in customer.
    private string Root => Path.Combine(_env.ContentRootPath, "App_Data");

    public async Task<ReceiptFile?> GetOrCreateAsync(string userId, int orderId)
    {
        var order = await _orders.GetUserDetailsAsync(userId, orderId);
        var status = order is null ? (OrderStatus?)null : (OrderStatus)order.Status;
        if (order is null || status is OrderStatus.PaymentInitiated or OrderStatus.Cancelled) return null;   // nothing paid, no receipt

        var downloadName = $"{order.OrderNumber}-receipt.pdf";
        if (!string.IsNullOrEmpty(order.ReceiptPath))
        {
            var existing = Path.GetFullPath(Path.Combine(Root, order.ReceiptPath));
            if (existing.StartsWith(Path.GetFullPath(Root)) && File.Exists(existing)) return new ReceiptFile(existing, downloadName);
        }

        var model = (await _customerOrders.GetDetailsAsync(userId, orderId))!;
        var relative = Path.Combine("receipts", $"{order.OrderNumber}.pdf");
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        QuestPDF.Settings.License = LicenseType.Community;
        string Money(decimal v) => "Rs " + v.ToString("N2");     // the PDF font has no rupee symbol, so we write Rs

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(10));

            page.Header().Column(c =>
            {
                c.Item().Text("GroceryMart").FontSize(22).Bold().FontColor("#2a6444");
                c.Item().Text("Payment receipt / tax invoice").FontColor(Colors.Grey.Darken1);
                c.Item().PaddingTop(8).LineHorizontal(1).LineColor("#2a6444");
            });

            page.Content().PaddingVertical(15).Column(col =>
            {
                col.Spacing(12);
                col.Item().Row(r =>
                {
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Order").Bold();
                        c.Item().Text(model.OrderNumber);
                        c.Item().Text($"Placed: {model.PlacedAt:dd MMM yyyy, HH:mm}");
                        c.Item().Text($"Payment ID: {model.RazorpayPaymentId}");
                    });
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Billed and delivered to").Bold();
                        c.Item().Text(model.CustomerName);
                        c.Item().Text(model.ShippingAddress);
                        c.Item().Text($"{model.ShippingCity} - {model.ShippingPincode}");
                    });
                });

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.RelativeColumn(4); c.RelativeColumn(1.5f); c.RelativeColumn(1); c.RelativeColumn(1.7f); });
                    t.Header(h =>
                    {
                        foreach (var title in new[] { "Item", "Price", "Qty", "Total" })
                            h.Cell().Background("#e8f4ed").Padding(5).Text(title).Bold();
                    });
                    foreach (var i in model.Items)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{i.ProductName} ({i.Unit})");
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(Money(i.UnitPrice));
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(i.Quantity.ToString());
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(Money(i.LineTotal));
                    }
                });

                col.Item().AlignRight().Width(230).Column(c =>
                {
                    c.Item().Row(r => { r.RelativeItem().Text("Subtotal"); r.ConstantItem(90).AlignRight().Text(Money(model.SubTotal)); });
                    foreach (var tax in model.Taxes)
                        c.Item().Row(r => { r.RelativeItem().Text(tax.Name); r.ConstantItem(90).AlignRight().Text(Money(tax.Amount)); });
                    c.Item().PaddingTop(4).BorderTop(1).Row(r =>
                    {
                        r.RelativeItem().Text("Grand total").Bold();
                        r.ConstantItem(90).AlignRight().Text(Money(model.GrandTotal)).Bold();
                    });
                    if (model.WalletUsed > 0)
                    {
                        c.Item().Row(r => { r.RelativeItem().Text("Paid from wallet"); r.ConstantItem(90).AlignRight().Text("-" + Money(model.WalletUsed)); });
                        c.Item().Row(r => { r.RelativeItem().Text("Paid by card"); r.ConstantItem(90).AlignRight().Text(Money(model.PaidByCard)); });
                    }
                });
            });

            page.Footer().AlignCenter().Text("Thank you for shopping with GroceryMart.").FontColor(Colors.Grey.Darken1);
        })).GeneratePdf(full);

        await _payments.SetReceiptPathAsync(orderId, relative);
        return new ReceiptFile(full, downloadName);
    }
}
