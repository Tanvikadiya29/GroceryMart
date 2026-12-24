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
    private readonly IWalletRepository _wallet;
    private readonly IEmailService _email;
    private readonly IDeliveryService _delivery;

    public AdminOrderService(IOrderRepository orders, UserManager<AppUser> users, IWalletRepository wallet, IEmailService email, IDeliveryService delivery)
    {
        _orders = orders;
        _users = users;
        _wallet = wallet;
        _email = email;
        _delivery = delivery;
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
        var agent = order.DeliveryAgentId is null ? null : await _users.FindByIdAsync(order.DeliveryAgentId);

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
            WalletUsed = order.WalletUsed,
            RazorpayPaymentId = order.RazorpayPaymentId,
            CancelReason = order.CancelReason,
            CancelledAt = order.CancelledAt,
            RefundedToWallet = status == OrderStatus.Cancelled ? await _wallet.GetRefundForOrderAsync(order.Id) : 0m,
            CanAdminCancel = OrderStatusRules.AdminCanCancel(status),
            // Cancel has its own form (with a reason box); the moving buttons never include it.
            // Cancel, Ship (needs an agent) and Delivered (agent only) are not plain buttons.
            NextStatuses = OrderStatusRules.NextStatuses(status).Where(s => s is not (OrderStatus.Cancelled or OrderStatus.Shipped or OrderStatus.Delivered)).ToList(),
            CanShip = status == OrderStatus.Processing,
            DeliveryAgentId = order.DeliveryAgentId,
            DeliveryAgentName = agent?.FullName,
            DeliveredAt = order.DeliveredAt,
            Agents = status is OrderStatus.Processing or OrderStatus.Shipped ? await _delivery.GetActiveAgentOptionsAsync() : new()
        };
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, OrderStatus newStatus)
    {
        if (newStatus == OrderStatus.Cancelled) return new ServiceResult(false, "Use the Cancel order form (it records a reason and refunds paid orders).");
        if (newStatus == OrderStatus.Shipped) return new ServiceResult(false, "Choose a delivery agent to ship this order.");
        if (newStatus == OrderStatus.Delivered) return new ServiceResult(false, "Only the assigned delivery agent can mark an order delivered.");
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

    public async Task<ServiceResult> CancelAsync(int id, string? reason)
    {
        if (reason is { Length: > 300 }) return new ServiceResult(false, "The reason can be at most 300 characters.");

        var result = await _orders.CancelByAdminAsync(id, reason);
        if (!result.Succeeded) return new ServiceResult(false, result.Error);

        // Tell the customer (background; a mail problem never undoes the cancellation).
        var customer = await _users.FindByIdAsync(result.UserId!);
        if (customer?.Email is not null)
            _ = _email.SendOrderCancelledEmailAsync(customer.Email, customer.FullName, result.OrderNumber!, reason, result.Refunded);
        return new ServiceResult(true, result.Refunded > 0 ? $"Order cancelled. ₹{result.Refunded:N2} was refunded to the customer's wallet." : "Order cancelled.");
    }

    public async Task<ServiceResult> ShipAsync(int id, string agentId)
    {
        var order = await _orders.GetByIdAsync(id);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if (order.Status != (int)OrderStatus.Processing) return new ServiceResult(false, "Only an order that is being processed can be shipped.");
        if (!await IsActiveAgentAsync(agentId)) return new ServiceResult(false, "Choose an active delivery agent.");
        return await _orders.ShipAsync(id, agentId) ? new ServiceResult(true) : new ServiceResult(false, "The order changed meanwhile. Reload and try again.");
    }

    public async Task<ServiceResult> ReassignAsync(int id, string agentId)
    {
        var order = await _orders.GetByIdAsync(id);
        if (order is null) return new ServiceResult(false, "Order not found.");
        if (order.Status != (int)OrderStatus.Shipped) return new ServiceResult(false, "Only a shipped order can be given to another agent.");
        if (!await IsActiveAgentAsync(agentId)) return new ServiceResult(false, "Choose an active delivery agent.");
        return await _orders.ReassignAsync(id, agentId) ? new ServiceResult(true) : new ServiceResult(false, "The order changed meanwhile. Reload and try again.");
    }

    private async Task<bool> IsActiveAgentAsync(string agentId) =>
        (await _delivery.GetActiveAgentOptionsAsync()).Any(a => a.Id == agentId);

    // One query for all customers on the page, instead of one per row.
    private async Task<Dictionary<string, AppUser>> LoadCustomersAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _users.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);
    }
}
