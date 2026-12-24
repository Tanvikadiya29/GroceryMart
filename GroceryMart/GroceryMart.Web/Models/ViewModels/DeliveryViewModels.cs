using System.ComponentModel.DataAnnotations;
using GroceryMart.Web.Models.Enums;

namespace GroceryMart.Web.Models.ViewModels;

// ----- admin: managing agents -----
public class AgentRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public int OpenOrders { get; set; }            // shipped, not yet delivered
}

public class AgentCreateViewModel
{
    [Required, StringLength(100)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(200)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a 10-digit mobile number.")] public string Mobile { get; set; } = string.Empty;
}

public class AgentListViewModel
{
    public List<AgentRowViewModel> Agents { get; set; } = new();
    public AgentCreateViewModel Form { get; set; } = new();
}

public record AgentOption(string Id, string Name);

// ----- the agent's own pages (no prices, totals or payment details anywhere) -----
public class AgentDeliveryLineViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class AgentDeliveryViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public DateTime ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public List<AgentDeliveryLineViewModel> Items { get; set; } = new();
}

public class AgentDeliveriesPageViewModel
{
    public bool ShowDelivered { get; set; }
    public List<AgentDeliveryViewModel> Orders { get; set; } = new();
}

public class AgentPasswordViewModel
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string NewPassword { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "The two passwords do not match.")] public string ConfirmPassword { get; set; } = string.Empty;
}
