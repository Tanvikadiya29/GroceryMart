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
}
