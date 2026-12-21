using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // If cookie is corrupted (empty LanID), force re-login
        if (string.IsNullOrWhiteSpace(lanId))
            return RedirectToAction("Logout", "Login");

        var model = await _dashboardService.GetDashboardData(lanId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> FilterTasks(string filter)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(lanId))
            return Content("Session expired.");

        var tasks = await _dashboardService.GetFilteredTasks(lanId, filter ?? "all");
        return PartialView("_TaskTable", tasks);
    }
}
