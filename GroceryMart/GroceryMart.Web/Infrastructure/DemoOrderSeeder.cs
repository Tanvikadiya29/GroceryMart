using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Infrastructure;

// OPTIONAL, development only. Creates ~24 fake orders over the last 30 days so the admin order screens
// (and later the dashboard charts) have something to show before real checkout exists.
// Turn it on with the user secret  "Seed": { "DemoOrders": true }.
// Everything it creates is easy to find and remove:
//   DELETE FROM orders WHERE order_number LIKE 'DEMO-%';
//   DELETE FROM users  WHERE email = 'demo.customer@example.com';
public static class DemoOrderSeeder
{
    private const string DemoEmail = "demo.customer@example.com";

    public static async Task SeedAsync(IServiceProvider services, IHostEnvironment env, IConfiguration config)
    {
        if (!env.IsDevelopment() || !config.GetValue<bool>("Seed:DemoOrders")) return;

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GroceryMartDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoOrderSeeder");

        if (await db.Orders.AnyAsync(o => o.OrderNumber.StartsWith("DEMO-"))) return;   // already seeded

        var customer = await users.FindByEmailAsync(DemoEmail);
        if (customer is null)
        {
            customer = new AppUser
            {
                UserName = DemoEmail, Email = DemoEmail, EmailConfirmed = true, FullName = "Demo Customer",
                Address = "12 Garden Road", City = "Ahmedabad", Pincode = "380001"
            };
            // Nobody needs to log in as this user, so the password is random and thrown away.
            var created = await users.CreateAsync(customer, $"Demo-{Guid.NewGuid():N}A1a");
            if (!created.Succeeded) { logger.LogError("Demo customer not created."); return; }
            await users.AddToRoleAsync(customer, AppRoles.Customer);
        }

        var products = await db.Products.AsNoTracking().Where(p => p.IsActive).ToListAsync();
        var taxes = await db.TaxConfigs.AsNoTracking().Where(t => t.IsActive && t.AppliesTo == (int)TaxAppliesTo.AllOrders).ToListAsync();
        if (products.Count == 0) return;

        // A believable mix: mostly delivered, a few in every other state.
        var statuses = new List<OrderStatus>();
        void Add(OrderStatus s, int n) { for (var i = 0; i < n; i++) statuses.Add(s); }
        Add(OrderStatus.Delivered, 9); Add(OrderStatus.Shipped, 3); Add(OrderStatus.Processing, 3);
        Add(OrderStatus.Paid, 4); Add(OrderStatus.PaymentInitiated, 2); Add(OrderStatus.Cancelled, 3);

        var rng = new Random(42);   // fixed seed: the same demo data every time
        var now = DateTime.UtcNow;
        var n = 0;

        foreach (var status in statuses)
        {
            n++;
            var placed = DateTime.SpecifyKind(now.AddDays(-rng.Next(0, 30)).AddMinutes(-rng.Next(0, 1440)), DateTimeKind.Unspecified);
            var order = new Order
            {
                OrderNumber = $"DEMO-{placed:yyyyMMdd}-{n:000}",
                UserId = customer.Id,
                Status = (int)status,
                ShippingAddress = customer.Address ?? "12 Garden Road",
                ShippingCity = customer.City ?? "Ahmedabad",
                ShippingPincode = customer.Pincode ?? "380001",
                PlacedAt = placed,
                UpdatedAt = placed.AddHours(rng.Next(1, 48))
            };

            foreach (var product in products.OrderBy(_ => rng.Next()).Take(rng.Next(1, 5)))
            {
                var qty = rng.Next(1, 5);
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id, ProductName = product.Name, Unit = product.Unit,
                    UnitPrice = product.PricePerUnit, Quantity = qty, LineTotal = product.PricePerUnit * qty
                });
            }
            order.SubTotal = order.OrderItems.Sum(i => i.LineTotal);

            foreach (var tax in taxes)
            {
                var isPercent = tax.Type == (int)TaxType.Percentage;
                // The plan waives the delivery charge on orders over 500.
                if (!isPercent && tax.Name.Contains("Delivery", StringComparison.OrdinalIgnoreCase) && order.SubTotal > 500) continue;

                var amount = isPercent ? Math.Round(order.SubTotal * tax.Rate / 100m, 2) : tax.Rate;
                order.OrderTaxDetails.Add(new OrderTaxDetail { TaxName = tax.Name, TaxRate = tax.Rate, TaxAmount = amount });
            }
            order.TaxTotal = order.OrderTaxDetails.Sum(t => t.TaxAmount);
            order.GrandTotal = order.SubTotal + order.TaxTotal;

            if (status != OrderStatus.PaymentInitiated)
                order.RazorpayPaymentId = $"pay_DEMO{n:0000}";

            db.Orders.Add(order);
        }

        await db.SaveChangesAsync();
        logger.LogWarning("Demo data: {Count} demo orders created (Seed:DemoOrders is on).", statuses.Count);
    }
}
