using System.Security.Cryptography;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Services.Implementations;

public class DeliveryService : IDeliveryService
{
    private readonly IOrderRepository _orders;
    private readonly UserManager<AppUser> _users;
    private readonly IEmailService _email;

    public DeliveryService(IOrderRepository orders, UserManager<AppUser> users, IEmailService email)
    {
        _orders = orders;
        _users = users;
        _email = email;
    }

    // ---------------- admin ----------------

    public async Task<List<AgentRowViewModel>> ListAgentsAsync()
    {
        var agents = await _users.GetUsersInRoleAsync(AppRoles.DeliveryAgent);
        var open = await _orders.GetOpenCountsByAgentAsync();
        return agents.OrderByDescending(a => a.IsActive).ThenBy(a => a.FullName)
            .Select(a => new AgentRowViewModel
            {
                Id = a.Id, FullName = a.FullName, Email = a.Email ?? "", Phone = a.PhoneNumber, IsActive = a.IsActive,
                OpenOrders = open.GetValueOrDefault(a.Id)
            }).ToList();
    }

    public async Task<List<AgentOption>> GetActiveAgentOptionsAsync() =>
        (await _users.GetUsersInRoleAsync(AppRoles.DeliveryAgent))
            .Where(a => a.IsActive).OrderBy(a => a.FullName).Select(a => new AgentOption(a.Id, a.FullName)).ToList();

    public async Task<CreateAgentResult> CreateAgentAsync(AgentCreateViewModel model)
    {
        var email = model.Email.Trim();
        if (await _users.FindByEmailAsync(email) is not null)
            return new CreateAgentResult(false, "Someone with this email already exists.");

        var password = GeneratePassword();
        var user = new AppUser
        {
            UserName = email, Email = email, EmailConfirmed = true,
            FullName = model.FullName.Trim(), PhoneNumber = model.Mobile.Trim(),
            IsActive = true, MustChangePassword = true,
            CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
        };
        var created = await _users.CreateAsync(user, password);
        if (!created.Succeeded) return new CreateAgentResult(false, created.Errors.First().Description);
        await _users.AddToRoleAsync(user, AppRoles.DeliveryAgent);
        return new CreateAgentResult(true, TempPassword: password);
    }

    public async Task<ServiceResult> SetActiveAsync(string agentId, bool active)
    {
        var user = await _users.FindByIdAsync(agentId);
        if (user is null || !await _users.IsInRoleAsync(user, AppRoles.DeliveryAgent))
            return new ServiceResult(false, "Delivery agent not found.");

        if (!active)
        {
            var open = (await _orders.GetOpenCountsByAgentAsync()).GetValueOrDefault(agentId);
            if (open > 0) return new ServiceResult(false, $"{user.FullName} still has {open} order(s) to deliver. Reassign them first.");
        }
        user.IsActive = active;
        await _users.UpdateAsync(user);
        if (!active) await _users.UpdateSecurityStampAsync(user);   // signs the agent out of any open session
        return new ServiceResult(true);
    }

    // ---------------- the agent ----------------

    public async Task<AgentDeliveriesPageViewModel> GetMyDeliveriesAsync(string agentId, bool delivered)
    {
        var orders = await _orders.GetAgentOrdersAsync(agentId, delivered, 50);
        var customers = await LoadCustomersAsync(orders.Select(o => o.UserId));
        return new AgentDeliveriesPageViewModel { ShowDelivered = delivered, Orders = orders.Select(o => ToRow(o, customers)).ToList() };
    }

    public async Task<AgentDeliveryViewModel?> GetMyDeliveryAsync(string agentId, int orderId)
    {
        var order = await _orders.GetAgentOrderAsync(agentId, orderId);
        if (order is null) return null;
        var customers = await LoadCustomersAsync(new[] { order.UserId });
        return ToRow(order, customers);
    }

    public async Task<ServiceResult> MarkDeliveredAsync(string agentId, int orderId)
    {
        var agent = await _users.FindByIdAsync(agentId);
        if (agent is null || !agent.IsActive) return new ServiceResult(false, "Your account is not active.");

        var order = await _orders.GetAgentOrderAsync(agentId, orderId);
        if (order is null) return new ServiceResult(false, "This order is not assigned to you.");
        if (order.Status == (int)OrderStatus.Delivered) return new ServiceResult(false, "This order is already marked delivered.");

        if (!await _orders.MarkDeliveredAsync(orderId, agentId))
            return new ServiceResult(false, "This order can no longer be marked delivered.");

        var customer = await _users.FindByIdAsync(order.UserId);
        if (customer?.Email is not null)
            _ = _email.SendOrderDeliveredEmailAsync(customer.Email, customer.FullName, order.OrderNumber, agent.FullName);
        return new ServiceResult(true);
    }

    // ---------------- helpers ----------------

    private async Task<Dictionary<string, AppUser>> LoadCustomersAsync(IEnumerable<string> ids)
    {
        var list = ids.Distinct().ToList();
        return await _users.Users.AsNoTracking().Where(u => list.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
    }

    // The agent sees where to go and what to hand over. No prices, totals, wallet or payment data.
    private static AgentDeliveryViewModel ToRow(Models.Entities.Order o, Dictionary<string, AppUser> customers)
    {
        customers.TryGetValue(o.UserId, out var c);
        return new AgentDeliveryViewModel
        {
            Id = o.Id, OrderNumber = o.OrderNumber, Status = (OrderStatus)o.Status,
            CustomerName = c?.FullName ?? "Customer", CustomerPhone = c?.PhoneNumber,
            Address = o.ShippingAddress, City = o.ShippingCity, Pincode = o.ShippingPincode,
            ItemCount = o.OrderItems.Sum(i => i.Quantity), ShippedAt = o.UpdatedAt, DeliveredAt = o.DeliveredAt,
            Items = o.OrderItems.Select(i => new AgentDeliveryLineViewModel { ProductName = i.ProductName, Unit = i.Unit, Quantity = i.Quantity }).ToList()
        };
    }

    // 12 characters, always has an upper-case letter, a lower-case letter and a digit (what Identity requires).
    private static string GeneratePassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ", lower = "abcdefghijkmnopqrstuvwxyz", digits = "23456789";
        var all = upper + lower + digits;
        var chars = new List<char> { upper[RandomNumberGenerator.GetInt32(upper.Length)], lower[RandomNumberGenerator.GetInt32(lower.Length)], digits[RandomNumberGenerator.GetInt32(digits.Length)] };
        while (chars.Count < 12) chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        return new string(chars.OrderBy(_ => RandomNumberGenerator.GetInt32(1000)).ToArray());
    }
}
