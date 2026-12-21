using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Infrastructure;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Authorize]
public class TeamController : Controller
{
    private readonly ITeamService _teamService;
    private readonly ADService _adService;

    public TeamController(ITeamService teamService, ADService adService)
    {
        _teamService = teamService;
        _adService = adService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Check HasDR from claim (set at login from AD)
        var hasDR = User.FindFirstValue("HasDR");
        if (hasDR != "True")
            return RedirectToAction("Index", "Dashboard");

        // Get direct reports from AD
        var drList = _adService.GetDirectReports(lanId);

        var model = new Models.ViewModels.TeamListModel
        {
            Members = drList.Select(dr => new Models.ViewModels.TeamMemberSummary
            {
                LanID = dr.LanID,
                EmployeeName = dr.Name,
                Email = dr.Email,
                Designation = dr.Designation,
                Department = dr.Department
            }).ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MemberTasks(string id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var hasDR = User.FindFirstValue("HasDR");
        if (hasDR != "True")
            return RedirectToAction("Index", "Dashboard");

        // Validate that this member is a direct report of current user (from AD)
        var drList = _adService.GetDirectReports(lanId);
        var member = drList.FirstOrDefault(d => d.LanID.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (member == null)
            return Forbid();

        var model = await _teamService.GetMemberTasksWithCounts(id, member.Name);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> FilterTasks(string lanId, string filter)
    {
        var currentUser = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Validate DR relationship
        var drList = _adService.GetDirectReports(currentUser);
        if (!drList.Any(d => d.LanID.Equals(lanId, StringComparison.OrdinalIgnoreCase)))
            return Forbid();

        var tasks = await _teamService.GetMemberFilteredTasks(lanId, filter);
        return PartialView("_MemberTaskTable", tasks);
    }

    [HttpGet]
    public async Task<IActionResult> Timeline(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var hasDR = User.FindFirstValue("HasDR");
        if (hasDR != "True")
            return RedirectToAction("Index", "Dashboard");

        var model = await _teamService.GetMemberTaskTimeline(id, lanId);
        if (model == null)
            return Forbid();

        return View(model);
    }
}
