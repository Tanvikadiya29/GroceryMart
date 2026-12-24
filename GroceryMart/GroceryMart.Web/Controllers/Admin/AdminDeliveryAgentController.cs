using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Admin;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/DeliveryAgents")]
public class AdminDeliveryAgentController : Controller
{
    private readonly IDeliveryService _delivery;
    public AdminDeliveryAgentController(IDeliveryService delivery) => _delivery = delivery;

    [HttpGet("")]
    public async Task<IActionResult> Index() =>
        View(new AgentListViewModel { Agents = await _delivery.ListAgentsAsync() });

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AgentCreateViewModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _delivery.CreateAgentAsync(form);
            if (result.Succeeded)
            {
                // Shown once, on the next page only. The password itself is never stored in readable form.
                TempData["NewAgent"] = $"{form.FullName.Trim()}|{form.Email.Trim()}|{result.TempPassword}";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        return View(nameof(Index), new AgentListViewModel { Agents = await _delivery.ListAgentsAsync(), Form = form });
    }

    [HttpPost("{id}/Active"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(string id, bool active)
    {
        var result = await _delivery.SetActiveAsync(id, active);
        TempData["Toast"] = result.Succeeded ? (active ? "Agent activated." : "Agent deactivated.") : result.Error;
        TempData["ToastType"] = result.Succeeded ? "success" : "error";
        return RedirectToAction(nameof(Index));
    }
}
