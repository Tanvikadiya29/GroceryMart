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

    public CustomerOrderService(IOrderRepository orders, UserManager<AppUser> users)
    {
        _orders = orders;
        _users = users;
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
            RazorpayPaymentId = o.RazorpayPaymentId
        };
    }
}
