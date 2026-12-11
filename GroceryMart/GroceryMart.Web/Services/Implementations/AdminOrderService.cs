using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Services.Implementations;

public class AdminOrderService : IAdminOrderService
{
    private readonly IOrderRepository _orders;
    private readonly UserManager<AppUser> _users;

    public AdminOrderService(IOrderRepository orders, UserManager<AppUser> users)
    {
        _orders = orders;
        _users = users;
    }

    public async Task<OrderListViewModel> GetListAsync(OrderStatus? status, DateOnly? from, DateOnly? to, int page, int pageSize)
    {
        var result = await _orders.GetAdminPageAsync(status, from, to, page, pageSize);
        var customers = await LoadCustomersAsync(result.Items.Select(o => o.UserId));

        var rows = result.Items.Select(o =>
        {
            customers.TryGetValue(o.UserId, out var c);
            return new OrderAdminRowViewModel
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                CustomerName = c?.FullName ?? "(deleted user)",
                CustomerEmail = c?.Email ?? "",
                PlacedAt = o.PlacedAt,
                ItemCount = o.OrderItems.Sum(i => i.Quantity),
                GrandTotal = o.GrandTotal,
                Status = (OrderStatus)o.Status
            };
        }).ToList();

        return new OrderListViewModel
        {
            Orders = new PagedResult<OrderAdminRowViewModel>(rows, result.Page, result.PageSize, result.TotalCount),
            Status = status,
            From = from,
            To = to,
            StatusCounts = await _orders.GetStatusCountsAsync()
        };
    }

    public async Task<OrderDetailsViewModel?> GetDetailsAsync(int id)
    {
        var order = await _orders.GetDetailsAsync(id);
        if (order is null) return null;

        var customer = await _users.FindByIdAsync(order.UserId);
        var status = (OrderStatus)order.Status;

        return new OrderDetailsViewModel
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            Status = status,
            PlacedAt = order.PlacedAt,
            UpdatedAt = order.UpdatedAt,
            CustomerName = customer?.FullName ?? "(deleted user)",
            CustomerEmail = customer?.Email ?? "",
            ShippingAddress = order.ShippingAddress,
            ShippingCity = order.ShippingCity,
            ShippingPincode = order.ShippingPincode,
            Items = order.OrderItems.Select(i => new OrderLineViewModel
            {
                ProductName = i.ProductName,
                Unit = i.Unit,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                LineTotal = i.LineTotal
            }).ToList(),
            Taxes = order.OrderTaxDetails.Select(t => new OrderTaxLineViewModel
            {
                Name = t.TaxName,
                Rate = t.TaxRate,
                Amount = t.TaxAmount
            }).ToList(),
            SubTotal = order.SubTotal,
            TaxTotal = order.TaxTotal,
            GrandTotal = order.GrandTotal,
            RazorpayPaymentId = order.RazorpayPaymentId,
            NextStatuses = OrderStatusRules.NextStatuses(status)
        };
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, OrderStatus newStatus)
    {
        var order = await _orders.GetByIdAsync(id);
        if (order is null) return new ServiceResult(false, "Order not found.");

        var current = (OrderStatus)order.Status;
        if (!OrderStatusRules.NextStatuses(current).Contains(newStatus))
            return new ServiceResult(false, $"An order that is {current.Label().ToLower()} cannot be changed to {newStatus.Label().ToLower()}.");

        order.Status = (int)newStatus;
        // updated_at is "timestamp without time zone": Npgsql only accepts Kind=Unspecified there.
        order.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        await _orders.SaveAsync();
        return new ServiceResult(true);
    }

    // One query for all customers on the page, instead of one per row.
    private async Task<Dictionary<string, AppUser>> LoadCustomersAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _users.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);
    }
}
