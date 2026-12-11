using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers;

public class ProductController : Controller
{
    private const int PageSize = 12;
    private readonly IProductService _products;

    public ProductController(IProductService products) => _products = products;

    // /Product                       -> all products, page 1
    // /Product?category=fruits       -> only the Fruits category
    // /Product?category=fruits&page=2
    // MVC fills these parameters from the query string by name.
    public async Task<IActionResult> Index(string? category, int page = 1)
    {
        var model = await _products.GetListAsync(category, page, PageSize);
        if (model is null) return NotFound();
        return View(model);
    }
}
