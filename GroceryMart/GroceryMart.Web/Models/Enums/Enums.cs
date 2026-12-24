namespace GroceryMart.Web.Models.Enums;

// The database stores these as plain ints (see DOCS/database-schema.sql); the enums give the numbers names.
public enum TaxType { Percentage = 0, FixedAmount = 1 }

public enum TaxAppliesTo { AllOrders = 0, ByCategory = 1 }

public enum OrderStatus
{
    PaymentInitiated = 0,
    Paid = 1,
    Processing = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}

public static class OrderStatusRules
{
    // Where an order may go next (the admin's moving buttons). Paid is missing on purpose: only the payment gateway
    // confirmation moves an order to Paid. Cancelled is listed only where the ADMIN may cancel: until Processing.
    // Once an order is Shipped it can only be Delivered.
    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus current) => current switch
    {
        OrderStatus.PaymentInitiated => new[] { OrderStatus.Cancelled },
        OrderStatus.Paid => new[] { OrderStatus.Processing, OrderStatus.Cancelled },
        OrderStatus.Processing => new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
        OrderStatus.Shipped => new[] { OrderStatus.Delivered },
        _ => Array.Empty<OrderStatus>()   // Delivered and Cancelled are final
    };

    // The cancel rules in one place (the pages AND the server both ask these two questions).
    public static bool AdminCanCancel(OrderStatus s) => s is OrderStatus.PaymentInitiated or OrderStatus.Paid or OrderStatus.Processing;
    public static bool CustomerCanCancel(OrderStatus s) => s == OrderStatus.PaymentInitiated;   // only before paying
    public static bool IsPaid(OrderStatus s) => s is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered;

    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.PaymentInitiated => "Payment pending",
        _ => status.ToString()
    };

    // Tailwind classes for the status badge.
    public static string BadgeClass(this OrderStatus status) => status switch
    {
        OrderStatus.PaymentInitiated => "bg-gray-100 text-gray-700",
        OrderStatus.Paid => "bg-blue-50 text-blue-700",
        OrderStatus.Processing => "bg-amber-50 text-warning",
        OrderStatus.Shipped => "bg-purple-50 text-purple-700",
        OrderStatus.Delivered => "bg-primary-light text-primary-dark",
        OrderStatus.Cancelled => "bg-red-50 text-danger",
        _ => "bg-gray-100 text-gray-700"
    };
}

// ----- Profile -----
public enum Gender { Male = 0, Female = 1, Other = 2, PreferNotToSay = 3 }

public enum AddressType { Home = 0, Work = 1, Other = 2 }

public enum OtpPurpose { EmailChange = 0, MobileChange = 1 }

public static class ProfileLabels
{
    public static string Label(this Gender g) => g switch
    {
        Gender.Male => "Male",
        Gender.Female => "Female",
        Gender.Other => "Other",
        _ => "Prefer not to say"
    };
}

public enum WalletTransactionType { Refund = 0, Spent = 1 }
