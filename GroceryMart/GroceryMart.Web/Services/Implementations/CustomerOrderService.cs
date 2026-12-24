using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Services.Implementations;

// The customer's own view of their orders. Every call takes the userId and the repository filters by it,
// so asking for somebody else's order id simply finds nothing.
public class CustomerOrderService : ICustomerOrderService
{
    private readonly IOrderRepository _orders;
    private readonly UserManager<AppUser> _users;
    private readonly IWalletRepository _wallet;
    private readonly IReviewService _reviews;

    public CustomerOrderService(IOrderRepository orders, UserManager<AppUser> users, IWalletRepository wallet, IReviewService reviews)
    {
        _orders = orders;
        _users = users;
        _wallet = wallet;
        _reviews = reviews;
    }

    public async Task<MyOrderListViewModel> GetListAsync(string userId, int page, int pageSize)
    {
        var result = await _orders.GetUserPageAsync(userId, page, pageSize);
        var rows = result.Items.Select(o => new MyOrderRowViewModel
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            PlacedAt = o.PlacedAt,
            ItemCount = o.OrderItems.Sum(i => i.Quantity),
            GrandTotal = o.GrandTotal,
            Status = (OrderStatus)o.Status
        }).ToList();

        return new MyOrderListViewModel { Orders = new PagedResult<MyOrderRowViewModel>(rows, result.Page, result.PageSize, result.TotalCount) };
    }

    public async Task<OrderDetailsViewModel?> GetDetailsAsync(string userId, int id)
    {
        var o = await _orders.GetUserDetailsAsync(userId, id);
        if (o is null) return null;

        var user = await _users.FindByIdAsync(userId);
        return new OrderDetailsViewModel
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            Status = (OrderStatus)o.Status,
            PlacedAt = o.PlacedAt,
            UpdatedAt = o.UpdatedAt,
            CustomerName = user?.FullName ?? "",
            CustomerEmail = user?.Email ?? "",
            ShippingAddress = o.ShippingAddress,
            ShippingCity = o.ShippingCity,
            ShippingPincode = o.ShippingPincode,
            Items = o.OrderItems.Select(i => new OrderLineViewModel
            {
                ProductName = i.ProductName, Unit = i.Unit, UnitPrice = i.UnitPrice, Quantity = i.Quantity, LineTotal = i.LineTotal
            }).ToList(),
            Taxes = o.OrderTaxDetails.Select(t => new OrderTaxLineViewModel { Name = t.TaxName, Rate = t.TaxRate, Amount = t.TaxAmount }).ToList(),
            SubTotal = o.SubTotal,
            TaxTotal = o.TaxTotal,
            GrandTotal = o.GrandTotal,
            WalletUsed = o.WalletUsed,
            RazorpayPaymentId = o.RazorpayPaymentId,
            Review = (OrderStatus)o.Status == OrderStatus.Delivered ? await _reviews.GetSummaryAsync(o.Id) : null,
            DeliveredAt = o.DeliveredAt,
            DeliveryAgentName = o.DeliveryAgentId is null ? null : (await _users.FindByIdAsync(o.DeliveryAgentId))?.FullName,
            CancelReason = o.CancelReason,
            CancelledAt = o.CancelledAt,
            RefundedToWallet = (OrderStatus)o.Status == OrderStatus.Cancelled ? await _wallet.GetRefundForOrderAsync(o.Id) : 0m
        };
    }
}
