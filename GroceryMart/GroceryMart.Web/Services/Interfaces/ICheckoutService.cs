using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public record PlaceOrderResult(bool Succeeded, string? Error = null, int OrderId = 0);

public interface ICheckoutService
{
    // The address form pre-filled from the customer's profile, plus the cart and its tax breakdown.
    Task<CheckoutViewModel> PrepareAsync(string userId, CartOwner owner);

    // Re-checks everything on the server and saves the order as PaymentInitiated.
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, CheckoutViewModel form);
}

public interface ICustomerOrderService
{
    Task<MyOrderListViewModel> GetListAsync(string userId, int page, int pageSize);
    Task<OrderDetailsViewModel?> GetDetailsAsync(string userId, int id);
}
