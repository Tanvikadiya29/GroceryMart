using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Services.Implementations;

public class DashboardService : IDashboardService
{
    private const int MaxDays = 366;
    private const int LowStockLimit = 10;

    // Orders are stored in UTC; the shop's days are local days. Default +05:30 (India); override with Dashboard:UtcOffsetMinutes.
    private readonly TimeSpan _offset;
    private readonly IDashboardRepository _repo;
    private readonly UserManager<AppUser> _users;

    public DashboardService(IDashboardRepository repo, UserManager<AppUser> users, IConfiguration config)
    {
        _repo = repo;
        _users = users;
        _offset = TimeSpan.FromMinutes(config.GetValue("Dashboard:UtcOffsetMinutes", 330));
    }

    private DateOnly LocalToday => DateOnly.FromDateTime(DateTime.UtcNow + _offset);

    // local date -> the UTC instant that local day starts, as "unspecified" like the database columns
    private DateTime StartUtc(DateOnly localDate) =>
        DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue) - _offset, DateTimeKind.Unspecified);

    public async Task<DashboardViewModel> GetAsync(string? range, DateOnly? from, DateOnly? to)
    {
        var today = LocalToday;
        var vm = new DashboardViewModel();

        if (range == "custom" && from is not null && to is not null)
        {
            var f = from.Value; var t = to.Value;
            if (t < f) (f, t) = (t, f);
            if (t > today) t = today;
            if (f > t) f = t;
            if (t.DayNumber - f.DayNumber + 1 > MaxDays) { f = t.AddDays(-(MaxDays - 1)); vm.Warning = $"The range was shortened to the last {MaxDays} days."; }
            vm.Range = "custom"; vm.From = f; vm.To = t;
        }
        else
        {
            var days = range is "7" or "90" ? int.Parse(range) : 30;
            vm.Range = days.ToString(); vm.To = today; vm.From = today.AddDays(-(days - 1));
        }

        var fromUtc = StartUtc(vm.From);
        var toUtc = StartUtc(vm.To.AddDays(1));
        var prevFromUtc = StartUtc(vm.From.AddDays(-vm.Days));

        // ----- sales per day (days with no sales show 0, so the line has no gaps) -----
        var sales = await _repo.GetSalesOrdersAsync(fromUtc, toUtc);
        var byDay = sales.GroupBy(s => DateOnly.FromDateTime(s.PlacedAt + _offset))
            .ToDictionary(g => g.Key, g => (Revenue: g.Sum(x => x.Total), Orders: g.Count()));
        for (var d = vm.From; d <= vm.To; d = d.AddDays(1))
        {
            byDay.TryGetValue(d, out var v);
            vm.DayLabels.Add(d.ToString("dd MMM"));
            vm.DayRevenue.Add(v.Revenue);
            vm.DayOrders.Add(v.Orders);
        }
        vm.Current = new DashboardKpi { Revenue = sales.Sum(s => s.Total), Orders = sales.Count };

        var prev = await _repo.GetSalesOrdersAsync(prevFromUtc, fromUtc);
        vm.Previous = new DashboardKpi { Revenue = prev.Sum(s => s.Total), Orders = prev.Count };

        // ----- status mix: ALL orders placed in the range (this is where cancelled ones show) -----
        var counts = await _repo.GetStatusCountsAsync(fromUtc, toUtc);
        foreach (var s in Enum.GetValues<OrderStatus>())
            if (counts.TryGetValue((int)s, out var c) && c > 0)
                vm.Statuses.Add(new StatusSlice { Label = s.Label(), Count = c, Color = StatusColor(s) });

        vm.TopProducts = await _repo.GetTopProductsAsync(fromUtc, toUtc, 5);
        vm.Categories = await _repo.GetCategorySalesAsync(fromUtc, toUtc);

        // ----- needs attention (not tied to the range) -----
        vm.PaidWaiting = await _repo.CountByStatusAsync((int)OrderStatus.Paid);
        vm.PendingPayment = await _repo.CountByStatusAsync((int)OrderStatus.PaymentInitiated);
        vm.LowStock = await _repo.GetLowStockAsync(LowStockLimit, 8);
        vm.Customers = (await _users.GetUsersInRoleAsync(AppRoles.Customer)).Count;
        (vm.ReviewCount, vm.AverageRating) = await _repo.GetReviewStatsAsync();
        return vm;
    }

    // One fixed colour per status (the colour follows the status, never its position in the chart).
    private static string StatusColor(OrderStatus s) => s switch
    {
        OrderStatus.PaymentInitiated => "#9ca3af",
        OrderStatus.Paid => "#257de0",
        OrderStatus.Processing => "#f2a600",
        OrderStatus.Shipped => "#6a4ce2",
        OrderStatus.Delivered => "#008a17",
        OrderStatus.Cancelled => "#ec4647",
        _ => "#9ca3af"
    };
}
