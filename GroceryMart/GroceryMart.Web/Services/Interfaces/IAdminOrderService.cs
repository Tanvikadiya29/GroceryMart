using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IAdminOrderService
{
    Task<OrderListViewModel> GetListAsync(OrderStatus? status, DateOnly? from, DateOnly? to, int page, int pageSize);
    Task<OrderDetailsViewModel?> GetDetailsAsync(int id);

    // Moves the order to newStatus if the rules allow it (see OrderStatusRules).
    Task<ServiceResult> UpdateStatusAsync(int id, OrderStatus newStatus);

    // Admin cancel (until Processing). A paid order is refunded to the customer's wallet and its stock restored.
    Task<ServiceResult> CancelAsync(int id, string? reason);

    // Processing -> Shipped with a delivery agent. Only the agent can then mark it delivered.
    Task<ServiceResult> ShipAsync(int id, string agentId);
    // A shipped order moves to another (active) agent.
    Task<ServiceResult> ReassignAsync(int id, string agentId);
}
