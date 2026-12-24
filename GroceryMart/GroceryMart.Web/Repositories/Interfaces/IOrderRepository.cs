using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface IOrderRepository
{
    // Admin list, newest first. Every filter is optional; "to" is inclusive (the whole day counts).
    Task<PagedResult<Order>> GetAdminPageAsync(OrderStatus? status, DateOnly? from, DateOnly? to, int page, int pageSize);

    // How many orders are in each status (for the filter chips).
    Task<Dictionary<OrderStatus, int>> GetStatusCountsAsync();

    // One order with its items and tax lines (read-only).
    Task<Order?> GetDetailsAsync(int id);

    // Tracked entity, for changing the status.
    Task<Order?> GetByIdAsync(int id);
    // useWallet: in the SAME transaction, take min(balance, grand total) from the customer's wallet and record it on the order.
    Task AddAsync(Order order, bool useWallet = false);
    Task<int> CountWithPrefixAsync(string orderNumberPrefix);        // for GM-yyyyMMdd-NNNN numbering

    // A customer only ever sees their OWN orders: every query is filtered by userId.
    Task<PagedResult<Order>> GetUserPageAsync(string userId, int page, int pageSize);
    Task<Order?> GetUserDetailsAsync(string userId, int id);

    // Admin cancel. One transaction: flip the status (only if still cancellable), and for a PAID order also put the
    // stock back and credit the wallet. Safe to call twice: the second call changes nothing.
    Task<CancelOrderResult> CancelByAdminAsync(int orderId, string? reason);

    // Delivery agents. All return false when the order was not in the expected state (nothing changed).
    Task<bool> ShipAsync(int orderId, string agentId);                 // Processing -> Shipped + agent
    Task<bool> ReassignAsync(int orderId, string agentId);             // Shipped: another agent
    Task<bool> MarkDeliveredAsync(int orderId, string agentId);        // Shipped + THIS agent -> Delivered
    Task<List<Order>> GetAgentOrdersAsync(string agentId, bool delivered, int take);
    Task<Order?> GetAgentOrderAsync(string agentId, int id);
    Task<Dictionary<string, int>> GetOpenCountsByAgentAsync();

    Task SaveAsync();
}

public record CancelOrderResult(bool Succeeded, string? Error = null, string? UserId = null, string? OrderNumber = null, decimal Refunded = 0);
