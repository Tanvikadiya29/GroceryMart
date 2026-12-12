using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.ViewComponents;

// A view component is a mini controller + view you can drop into any page: <vc:cart-badge />.
// The header uses it so every page shows the right cart count without each controller passing it in.
public class CartBadgeViewComponent : ViewComponent
{
    private readonly ICartService _cart;
    private readonly ICartOwnerAccessor _owner;

    public CartBadgeViewComponent(ICartService cart, ICartOwnerAccessor owner)
    {
        _cart = cart;
        _owner = owner;
    }

    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await _cart.GetCountAsync(_owner.Resolve(create: false)));
}
