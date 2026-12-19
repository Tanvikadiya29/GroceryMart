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
    Task AddAsync(Order order);
    Task<int> CountWithPrefixAsync(string orderNumberPrefix);        // for GM-yyyyMMdd-NNNN numbering

    // A customer only ever sees their OWN orders: every query is filtered by userId.
    Task<PagedResult<Order>> GetUserPageAsync(string userId, int page, int pageSize);
    Task<Order?> GetUserDetailsAsync(string userId, int id);

    Task SaveAsync();
}
