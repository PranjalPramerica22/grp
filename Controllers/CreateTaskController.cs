using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Models.Requests;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

//[Authorize]
public class CreateTaskController : Controller
{
    private readonly ITaskCreationService _taskCreationService;

    public CreateTaskController(ITaskCreationService taskCreationService)
    {
        _taskCreationService = taskCreationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _taskCreationService.GetCreateTaskPage(lanId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewTaskRequest request)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (!ModelState.IsValid)
        {
            var model = await _taskCreationService.GetCreateTaskPage(lanId);
            model.ErrorMessage = "Please fill all required fields.";
            return View("Index", model);
        }

        try
        {
            await _taskCreationService.CreateNewTask(request, lanId);
            TempData["SuccessMessage"] = "Task created successfully!";
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            var model = await _taskCreationService.GetCreateTaskPage(lanId);
            model.ErrorMessage = $"Error creating task: {ex.Message}";
            return View("Index", model);
        }
    }
}
