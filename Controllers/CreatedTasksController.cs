using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Infrastructure;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Authorize]
public class CreatedTasksController : Controller
{
    private readonly ICreatedTaskService _createdTaskService;
    private readonly IFileStorageService _fileStorageService;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly ADService _adService;
    private readonly IConfiguration _configuration;

    public CreatedTasksController(ICreatedTaskService createdTaskService, IFileStorageService fileStorageService, INotificationService notificationService, IEmailService emailService, ADService adService, IConfiguration configuration)
    {
        _createdTaskService = createdTaskService;
        _fileStorageService = fileStorageService;
        _notificationService = notificationService;
        _emailService = emailService;
        _adService = adService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _createdTaskService.GetCreatedTasks(lanId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalComplete(int taskMasterId)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _createdTaskService.FinalCompleteTask(taskMasterId, lanId);

        if (result)
        {
            TempData["SuccessMessage"] = "Task marked as completed!";
            // Notify all assignees
            try
            {
                var creatorName = User.FindFirstValue(ClaimTypes.Name) ?? lanId;
                var tasks = await _createdTaskService.GetCreatedTasks(lanId);
                var task = tasks.Tasks.FirstOrDefault(t => t.TaskMasterID == taskMasterId);
                if (task != null)
                {
                    foreach (var assignee in task.Assignees)
                    {
                        await _notificationService.NotifyFinalComplete(assignee.UserLanID, lanId, creatorName, task.ProjectName);

                        // Send email to each assignee
                        try
                        {
                            var assigneeAd = _adService.GetUserAndManagerDetails(assignee.UserLanID);
                            if (assigneeAd != null && !string.IsNullOrWhiteSpace(assigneeAd.Email))
                            {
                                var emailModel = new Models.Entities.EmailNotificationModel
                                {
                                    AssigneeName = assigneeAd.Name,
                                    CreatorName = creatorName,
                                    ProjectName = task.ProjectName,
                                    TaskDescription = task.TaskToBeDone,
                                    CompletedDate = DateTime.Now.ToString("dd MMM yyyy"),
                                    Remarks = "Task has been marked as Final Completed by the creator.",
                                    LinkUrl = $"{_configuration["AppBaseUrl"]}/AssignedTasks/ViewTask/{assignee.TaskDetailsID}"
                                };
                                _emailService.SendTaskCompleted(assigneeAd.Email, emailModel);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }
        else
            TempData["ErrorMessage"] = "Cannot complete task. All assignees must have status Completed first.";

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Timeline(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(lanId))
            return RedirectToAction("Index", "Login");

        var model = await _createdTaskService.GetAssigneeTimeline(id, lanId);

        if (model == null)
        {
            TempData["ErrorMessage"] = "Task not found or you don't have access to this timeline.";
            return RedirectToAction("Index");
        }

        ViewBag.IsCreator = true;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRemark(int taskDetailsId, string remarks, IFormFile? attachment)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (string.IsNullOrWhiteSpace(remarks))
        {
            TempData["ErrorMessage"] = "Remarks are required.";
            return RedirectToAction("Timeline", new { id = taskDetailsId });
        }

        string? document = null;
        if (attachment != null && _fileStorageService.IsValidFile(attachment))
        {
            document = await _fileStorageService.SaveFile(attachment);
        }

        await _createdTaskService.AddCreatorRemark(taskDetailsId, lanId, remarks, document);

        // Notify assigned user
        try
        {
            var detail = await _createdTaskService.GetAssigneeTimeline(taskDetailsId, lanId);
            if (detail != null)
            {
                var creatorName = User.FindFirstValue(ClaimTypes.Name) ?? lanId;
                await _notificationService.NotifyCreatorRemark(detail.Assignment.UserLanID, lanId, creatorName, taskDetailsId);
            }
        }
        catch { }

        TempData["SuccessMessage"] = "Remark added successfully!";
        return RedirectToAction("Timeline", new { id = taskDetailsId });
    }
}
