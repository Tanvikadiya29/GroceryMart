using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class CartService : ICartService
{
    public const int MaxPerItem = 10;

    private readonly ICartRepository _carts;

    public CartService(ICartRepository carts) => _carts = carts;

    public async Task<CartViewModel> GetCartAsync(CartOwner? owner)
    {
        var cart = owner is null ? null : await _carts.FindAsync(owner);
        return ToViewModel(cart);
    }

    public async Task<int> GetCountAsync(CartOwner? owner) => (await GetCartAsync(owner)).ItemCount;

    public async Task<CartActionResult> AddAsync(CartOwner owner, int productId, int quantity)
    {
        if (quantity < 1) quantity = 1;

        var product = await _carts.GetProductAsync(productId);
        if (product is null || !product.IsActive) return Fail(null, "This product is not available.");
        if (product.StockQty < 1) return Fail(null, $"{product.Name} is out of stock.");

        var cart = await _carts.FindAsync(owner) ?? await _carts.CreateAsync(owner);
        var cap = Math.Min(MaxPerItem, product.StockQty);
        var item = cart.CartItems.FirstOrDefault(i => i.ProductId == productId);

        string? message = null;
        if (item is null)
        {
            var qty = Math.Min(quantity, cap);
            item = new CartItem { CartId = cart.Id, ProductId = productId, Quantity = qty, UnitPrice = product.PricePerUnit };
            cart.CartItems.Add(item);
            if (qty < quantity) message = $"Only {cap} available, added {qty}.";
        }
        else
        {
            if (item.Quantity >= cap) return Fail(cart, $"You already have the maximum ({cap}) of {product.Name}.");
            var qty = Math.Min(item.Quantity + quantity, cap);
            if (qty < item.Quantity + quantity) message = $"Maximum is {cap} of {product.Name}.";
            item.Quantity = qty;
            item.UnitPrice = product.PricePerUnit;      // remember the price the customer last saw
        }

        Touch(cart);
        await _carts.SaveAsync();

        // Re-read so a brand-new row comes back with its Product attached (the view model needs the name and price).
        cart = (await _carts.FindAsync(owner))!;
        return Ok(cart, productId, message ?? $"{product.Name} added to cart.");
    }

    public async Task<CartActionResult> SetQuantityAsync(CartOwner owner, int productId, int quantity)
    {
        var cart = await _carts.FindAsync(owner);
        var item = cart?.CartItems.FirstOrDefault(i => i.ProductId == productId);
        if (cart is null || item is null) return Fail(cart, "That item is not in your cart.");

        if (quantity <= 0) return await RemoveAsync(owner, productId);

        var product = await _carts.GetProductAsync(productId);
        var cap = product is { IsActive: true } ? Math.Min(MaxPerItem, product.StockQty) : 0;

        string? message = null;
        if (quantity > cap)
        {
            // Never let the quantity go UP past what can be bought; going down is always allowed.
            if (quantity > item.Quantity) return Fail(cart, cap == 0 ? "This item is no longer available." : $"Only {cap} available.");
            message = $"Only {cap} available.";
            quantity = cap > 0 ? cap : quantity;
        }

        item.Quantity = quantity;
        if (product is not null) item.UnitPrice = product.PricePerUnit;
        Touch(cart);
        await _carts.SaveAsync();
        return Ok(cart, productId, message);
    }

    public async Task<CartActionResult> RemoveAsync(CartOwner owner, int productId)
    {
        var cart = await _carts.FindAsync(owner);
        var item = cart?.CartItems.FirstOrDefault(i => i.ProductId == productId);
        if (cart is null || item is null) return Fail(cart, "That item is not in your cart.");

        _carts.RemoveItem(item);
        cart.CartItems.Remove(item);
        Touch(cart);
        await _carts.SaveAsync();
        return Ok(cart, productId, "Item removed.");
    }

    public async Task MergeGuestCartAsync(string guestId, string userId)
    {
        var guest = await _carts.FindByGuestAsync(guestId);
        if (guest is null) return;

        var mine = await _carts.FindByUserAsync(userId);
        if (mine is null)
        {
            // The customer had no cart: the guest cart simply becomes theirs.
            guest.UserId = userId;
            guest.SessionId = null;
            Touch(guest);
            await _carts.SaveAsync();
            return;
        }

        foreach (var g in guest.CartItems.ToList())
        {
            var same = mine.CartItems.FirstOrDefault(i => i.ProductId == g.ProductId);
            if (same is null)
            {
                g.Cart = mine;                       // move the row to the customer's cart
                g.CartId = mine.Id;
            }
            else
            {
                var cap = Math.Max(1, Math.Min(MaxPerItem, g.Product.StockQty));
                same.Quantity = Math.Min(same.Quantity + g.Quantity, cap);
                _carts.RemoveItem(g);
            }
        }
        _carts.RemoveCart(guest);
        Touch(mine);
        await _carts.SaveAsync();
    }

    // ---------- helpers ----------

    private static void Touch(Cart cart) =>
        cart.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    private static CartViewModel ToViewModel(Cart? cart)
    {
        var vm = new CartViewModel();
        if (cart is null) return vm;

        foreach (var i in cart.CartItems.OrderBy(i => i.AddedAt).ThenBy(i => i.Id))
        {
            var p = i.Product;
            var max = p.IsActive ? Math.Min(MaxPerItem, p.StockQty) : 0;
            string? note = null;
            if (!p.IsActive) note = "No longer available";
            else if (p.StockQty < 1) note = "Out of stock";
            else if (i.Quantity > max) note = $"Only {max} left, please reduce the quantity";

            vm.Items.Add(new CartItemViewModel
            {
                ProductId = p.Id,
                Name = p.Name,
                Unit = p.Unit,
                ImagePath = p.ImagePath,
                UnitPrice = p.PricePerUnit,
                Quantity = i.Quantity,
                MaxQuantity = max,
                Available = note is null,
                PriceChanged = i.UnitPrice != p.PricePerUnit,
                Note = note
            });
        }
        return vm;
    }

    private static CartActionResult Ok(Cart cart, int productId, string? message)
    {
        var vm = ToViewModel(cart);
        var line = vm.Items.FirstOrDefault(i => i.ProductId == productId);
        return new CartActionResult
        {
            Success = true,
            Message = message,
            Count = vm.ItemCount,
            Subtotal = vm.Subtotal.ToString("N2"),
            ProductId = productId,
            Quantity = line?.Quantity ?? 0,
            LineTotal = (line?.LineTotal ?? 0).ToString("N2"),
            MaxQuantity = line?.MaxQuantity ?? 0
        };
    }

    private static CartActionResult Fail(Cart? cart, string message)
    {
        var vm = ToViewModel(cart);
        return new CartActionResult { Success = false, Message = message, Count = vm.ItemCount, Subtotal = vm.Subtotal.ToString("N2") };
    }
}
