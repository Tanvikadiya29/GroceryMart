using GroceryMart.Web.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.ViewComponents;

// The round avatar + dropdown in the header: <vc:user-menu />. Only rendered for signed-in users.
public class UserMenuViewComponent : ViewComponent
{
    private readonly UserManager<AppUser> _users;
    public UserMenuViewComponent(UserManager<AppUser> users) => _users = users;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = await _users.GetUserAsync(UserClaimsPrincipal);
        return user is null ? Content(string.Empty) : View(user);
    }
}
