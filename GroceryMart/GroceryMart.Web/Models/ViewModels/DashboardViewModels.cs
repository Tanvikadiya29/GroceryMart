namespace GroceryMart.Web.Models.ViewModels;

public class DashboardKpi
{
    public decimal Revenue { get; set; }
    public int Orders { get; set; }
    public decimal AverageOrderValue => Orders == 0 ? 0 : Math.Round(Revenue / Orders, 2);
}

public class StatusSlice
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public string Color { get; set; } = "#9ca3af";
}

public class NamedValue
{
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }        // revenue before tax
    public int Quantity { get; set; }
}

public class LowStockItem
{
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
    public string Unit { get; set; } = string.Empty;
}

public class DashboardViewModel
{
    public string Range { get; set; } = "30";           // 7 | 30 | 90 | custom
    public DateOnly From { get; set; }                   // inclusive, in the shop's local date
    public DateOnly To { get; set; }                     // inclusive
    public int Days => To.DayNumber - From.DayNumber + 1;

    public DashboardKpi Current { get; set; } = new();
    public DashboardKpi Previous { get; set; } = new();  // the period of the same length just before

    public List<string> DayLabels { get; set; } = new();
    public List<decimal> DayRevenue { get; set; } = new();
    public List<int> DayOrders { get; set; } = new();

    public List<StatusSlice> Statuses { get; set; } = new();
    public List<NamedValue> TopProducts { get; set; } = new();
    public List<NamedValue> Categories { get; set; } = new();

    // Not tied to the date range: what needs doing now.
    public int PaidWaiting { get; set; }                 // Paid orders the admin has not started processing
    public int PendingPayment { get; set; }
    public int Customers { get; set; }
    public int ReviewCount { get; set; }
    public decimal AverageRating { get; set; }
    public List<LowStockItem> LowStock { get; set; } = new();

    public string? Warning { get; set; }                 // e.g. "custom range was shortened"
}
