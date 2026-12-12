using System.Security.Claims;

namespace GroceryMart.Web.Infrastructure;

// Names of authorization policies (same idea as AppRoles: one place, no typos).
public static class AppPolicies
{
    // Everyone except admins. Guests pass too; admins are refused. Used by the cart and checkout.
    public const string NotAdmin = "NotAdmin";
}

// Whose cart is this? A logged-in customer (UserId) or a guest we recognise by a cookie (GuestId).
public record CartOwner(string? UserId, string? GuestId);

public interface ICartOwnerAccessor
{
    // create = true  -> a guest without a cookie gets one now (use when something is ADDED to the cart).
    // create = false -> a guest without a cookie simply has no cart, so null (use for reading).
    CartOwner? Resolve(bool create);

    // After login the guest cart has been merged, so the guest cookie is no longer needed.
    void ForgetGuest();

    // The guest id from the cookie (null if there is none); used on login to find the guest cart.
    string? GetGuestId();
}

public class CartOwnerAccessor : ICartOwnerAccessor
{
    private const string CookieName = "gm_guest";
    private readonly IHttpContextAccessor _http;

    public CartOwnerAccessor(IHttpContextAccessor http) => _http = http;

    public CartOwner? Resolve(bool create)
    {
        var ctx = _http.HttpContext!;

        if (ctx.User.Identity?.IsAuthenticated == true)
        {
            var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is not null) return new CartOwner(userId, null);
        }

        var guestId = GetGuestId();
        if (guestId is null && create)
        {
            guestId = Guid.NewGuid().ToString("N");
            ctx.Response.Cookies.Append(CookieName, guestId, new CookieOptions
            {
                HttpOnly = true,                       // JavaScript cannot read it
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
                IsEssential = true,                    // needed for the cart to work at all
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            });
            ctx.Items[CookieName] = guestId;           // visible to the rest of THIS request
        }
        return guestId is null ? null : new CartOwner(null, guestId);
    }

    public string? GetGuestId()
    {
        var ctx = _http.HttpContext!;
        if (ctx.Items[CookieName] is string fresh) return fresh;

        // Accept only what we would have generated, so a tampered cookie cannot probe the database.
        return ctx.Request.Cookies.TryGetValue(CookieName, out var v) && Guid.TryParseExact(v, "N", out _) ? v : null;
    }

    public void ForgetGuest()
    {
        var ctx = _http.HttpContext!;
        ctx.Response.Cookies.Delete(CookieName);
        ctx.Items.Remove(CookieName);
    }
}
