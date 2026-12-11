using GroceryMart.Web.Models.Enums;

namespace GroceryMart.Web.Models.ViewModels;

public class OrderAdminRowViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public DateTime PlacedAt { get; set; }
    public int ItemCount { get; set; }
    public decimal GrandTotal { get; set; }
    public OrderStatus Status { get; set; }
}

public class OrderListViewModel
{
    public PagedResult<OrderAdminRowViewModel> Orders { get; set; } = new(new List<OrderAdminRowViewModel>(), 1, 12, 0);
    public OrderStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public Dictionary<OrderStatus, int> StatusCounts { get; set; } = new();
    public int TotalOrders => StatusCounts.Values.Sum();
    public bool HasFilters => Status is not null || From is not null || To is not null;
}

public class OrderLineViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderTaxLineViewModel
{
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}

public class OrderDetailsViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTime PlacedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string ShippingCity { get; set; } = string.Empty;
    public string ShippingPincode { get; set; } = string.Empty;

    public List<OrderLineViewModel> Items { get; set; } = new();
    public List<OrderTaxLineViewModel> Taxes { get; set; } = new();
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }

    public string? RazorpayPaymentId { get; set; }

    // The statuses this order may move to next (empty when it is final).
    public IReadOnlyList<OrderStatus> NextStatuses { get; set; } = Array.Empty<OrderStatus>();
}
