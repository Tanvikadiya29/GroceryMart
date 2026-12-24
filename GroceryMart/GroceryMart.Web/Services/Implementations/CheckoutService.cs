using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Services.Implementations;

public class CheckoutService : ICheckoutService
{
    private readonly ICartService _cart;
    private readonly IOrderRepository _orders;
    private readonly UserManager<AppUser> _users;
    private readonly IAddressService _addresses;
    private readonly IWalletRepository _wallet;

    public CheckoutService(ICartService cart, IOrderRepository orders, UserManager<AppUser> users, IAddressService addresses, IWalletRepository wallet)
    {
        _cart = cart;
        _orders = orders;
        _users = users;
        _addresses = addresses;
        _wallet = wallet;
    }

    public async Task<CheckoutViewModel> PrepareAsync(string userId, CartOwner owner)
    {
        var user = await _users.FindByIdAsync(userId);
        var saved = await _addresses.ListAsync(userId);

        // Pre-fill from Home if there is one, else the first saved address, else the old single address on the profile.
        var pick = saved.FirstOrDefault(a => a.Type == AddressType.Home) ?? saved.FirstOrDefault();
        return new CheckoutViewModel
        {
            Address = pick?.AddressLine ?? user?.Address ?? "",
            City = pick?.City ?? user?.City ?? "",
            Pincode = pick?.Pincode ?? user?.Pincode ?? "",
            SavedAddresses = saved,
            WalletBalance = await _wallet.GetBalanceAsync(userId),
            Cart = await _cart.GetCartAsync(owner)
        };
    }

    public async Task<PlaceOrderResult> PlaceOrderAsync(string userId, CheckoutViewModel form)
    {
        // Never trust the browser for money: the cart, prices and taxes are all read fresh from the database.
        var cart = await _cart.GetCartAsync(new CartOwner(userId, null));
        if (cart.IsEmpty) return new PlaceOrderResult(false, "Your cart is empty.");
        if (cart.HasUnavailable) return new PlaceOrderResult(false, "Some items in your cart are no longer available. Please review your cart.");

        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);   // see the Npgsql note in the roadmap
        var prefix = $"GM-{now:yyyyMMdd}-";
        var sequence = await _orders.CountWithPrefixAsync(prefix) + 1;

        var order = new Order
        {
            OrderNumber = $"{prefix}{sequence:0000}",
            UserId = userId,
            Status = (int)OrderStatus.PaymentInitiated,
            ShippingAddress = form.Address.Trim(),
            ShippingCity = form.City.Trim(),
            ShippingPincode = form.Pincode.Trim(),
            SubTotal = cart.Breakdown.SubTotal,
            TaxTotal = cart.Breakdown.TaxTotal,
            GrandTotal = cart.Breakdown.GrandTotal,
            PlacedAt = now,
            UpdatedAt = now
        };

        // Snapshots: copy name, unit and price so later product edits never change an old order.
        foreach (var i in cart.Items)
            order.OrderItems.Add(new OrderItem
            {
                ProductId = i.ProductId, ProductName = i.Name, Unit = i.Unit,
                UnitPrice = i.UnitPrice, Quantity = i.Quantity, LineTotal = i.LineTotal
            });

        // A waived delivery charge is not stored (it cost the customer nothing).
        foreach (var t in cart.Breakdown.Lines.Where(l => !l.Waived))
            order.OrderTaxDetails.Add(new OrderTaxDetail { TaxName = t.Name, TaxRate = t.Rate, TaxAmount = t.Amount });

        try
        {
            await _orders.AddAsync(order, form.UseWallet);   // order + items + tax rows (+ the wallet debit) in one transaction
        }
        catch (DbUpdateException)
        {
            // Almost always two orders getting the same number at the same moment. The cart is untouched, so retrying is safe.
            return new PlaceOrderResult(false, "We could not place your order. Please try again.");
        }

        // Optional "save to my addresses" tick. A problem here never fails the order, which is already placed.
        if (form.SaveToProfile)
        {
            var user = await _users.FindByIdAsync(userId);
            var existing = await _addresses.ListAsync(userId);
            var duplicate = existing.Any(a => a.AddressLine.Equals(order.ShippingAddress, StringComparison.OrdinalIgnoreCase)
                                              && a.Pincode == order.ShippingPincode);
            if (user is not null && !duplicate)
            {
                var type = Enum.IsDefined(form.SaveAs) ? form.SaveAs : AddressType.Other;
                if (type != AddressType.Other && existing.Any(a => a.Type == type)) type = AddressType.Other;   // that slot is taken
                await _addresses.SaveAsync(userId, new AddressFormViewModel
                {
                    Type = type, RecipientName = user.FullName, AddressLine = order.ShippingAddress,
                    City = order.ShippingCity, Pincode = order.ShippingPincode
                });
            }
        }

        // The cart is NOT cleared here: that happens when payment succeeds (Step 9).
        return new PlaceOrderResult(true, OrderId: order.Id);
    }
}
