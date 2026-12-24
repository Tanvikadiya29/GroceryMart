using System.Diagnostics;
using GroceryMart.Web.Services.Interfaces;
using GroceryMart.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IHomeService _homeService;

        public HomeController(ILogger<HomeController> logger, IHomeService homeService)
        {
            _logger = logger;
            _homeService = homeService;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole(Infrastructure.AppRoles.DeliveryAgent)) return RedirectToAction("Index", "AgentDelivery");
            return View(await _homeService.GetHomeAsync());
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
