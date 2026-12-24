namespace GroceryMart.Web.Infrastructure;

// One place for the role names so a typo cannot silently break [Authorize(Roles = ...)].
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
    public const string DeliveryAgent = "DeliveryAgent";
}
