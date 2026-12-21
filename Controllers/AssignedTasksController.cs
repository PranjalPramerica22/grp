using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Infrastructure;
using TaskTracker.Models.Requests;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Authorize]
public class AssignedTasksController : Controller
{
    private readonly IAssignedTaskService _assignedTaskService;
    private readonly IFileStorageService _fileStorageService;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly ADService _adService;
    private readonly IConfiguration _configuration;

    public AssignedTasksController(
        IAssignedTaskService assignedTaskService,
        IFileStorageService fileStorageService,
        INotificationService notificationService,
        IEmailService emailService,
        ADService adService,
        IConfiguration configuration)
    {
        _assignedTaskService = assignedTaskService;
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
        var model = await _assignedTaskService.GetAssignedTasks(lanId);
        return View(model);
    }

    /// <summary>
    /// Universal task view — works from email links, notifications, anywhere.
    /// Determines the logged-in user's role and shows appropriate view:
    /// - Assignee → Details page with update form
    /// - Creator → CreatedTasks/Timeline with remark form
    /// - Others → Read-only details
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ViewTask(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(lanId))
            return RedirectToAction("Index", "Login");

        var model = await _assignedTaskService.GetTaskDetail(id);
        if (model == null)
        {
            TempData["ErrorMessage"] = "Task not found.";
            return RedirectToAction("Index", "Dashboard");
        }

        // If current user is the ASSIGNEE → show Details with update
        if (model.Assignment.UserLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Details", new { id });
        }

        // If current user is the CREATOR → show CreatedTasks/Timeline with remark
        if (model.Assignment.CreatedByLanID != null &&
            model.Assignment.CreatedByLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Timeline", "CreatedTasks", new { id });
        }

        // Others → show read-only Details
        ViewBag.CanUpdate = false;
        return View("Details", model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(lanId))
            return RedirectToAction("Index", "Login");

        var model = await _assignedTaskService.GetTaskDetail(id);

        if (model == null)
        {
            TempData["ErrorMessage"] = "Task not found or you don't have access.";
            return RedirectToAction("Index");
        }

        // Determine if the current user is the assigned user (can update)
        ViewBag.CanUpdate = model.Assignment.UserLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase);
        ViewBag.IsCreator = model.Assignment.CreatedByLanID != null && model.Assignment.CreatedByLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(UpdateStatusRequest request, IFormFile? attachment)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Security: Verify the current user is the assigned user
        var detail = await _assignedTaskService.GetTaskDetail(request.TaskDetailsID);
        if (detail == null)
            return NotFound();

        if (!detail.Assignment.UserLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        if (string.IsNullOrWhiteSpace(request.Remarks))
        {
            TempData["ErrorMessage"] = "Remarks are mandatory.";
            return RedirectToAction("Details", new { id = request.TaskDetailsID });
        }

        // Handle "Remarks Only" (Status=0) — no status change, just add trail entry
        if (request.Status == 0)
        {
            // Handle file upload
            if (attachment != null && _fileStorageService.IsValidFile(attachment))
                request.Document = await _fileStorageService.SaveFile(attachment);

            // Use the remark-only approach (adds trail with Status=0)
            await _assignedTaskService.UpdateStatus(new UpdateStatusRequest
            {
                TaskDetailsID = request.TaskDetailsID,
                Status = 0,
                Remarks = request.Remarks,
                Document = request.Document
            }, lanId);

            TempData["SuccessMessage"] = "Remark added successfully!";
            return RedirectToAction("Details", new { id = request.TaskDetailsID });
        }

        // Validate ActualHours when completing
        if (request.Status == 5 && !request.ActualHours.HasValue)
        {
            TempData["ErrorMessage"] = "Actual Hours Taken is required when marking as Completed.";
            return RedirectToAction("Details", new { id = request.TaskDetailsID });
        }

        // Handle file upload
        if (attachment != null)
        {
            if (!_fileStorageService.IsValidFile(attachment))
            {
                TempData["ErrorMessage"] = $"Invalid file. Allowed: {_fileStorageService.GetAllowedExtensions()}, Max: 10MB";
                return RedirectToAction("Details", new { id = request.TaskDetailsID });
            }

            request.Document = await _fileStorageService.SaveFile(attachment);
        }

        await _assignedTaskService.UpdateStatus(request, lanId);

        // Notify task creator about status change
        try
        {
            var statusNames = new Dictionary<int, string> { {1,"Pending"},{2,"In Progress"},{3,"Needs Review"},{4,"Cancelled"},{5,"Completed"} };
            var statusName = statusNames.ContainsKey(request.Status) ? statusNames[request.Status] : "Updated";
            var userName = User.FindFirstValue(ClaimTypes.Name) ?? lanId;
            if (detail.Assignment.CreatedByLanID != null && !detail.Assignment.CreatedByLanID.Equals(lanId, StringComparison.OrdinalIgnoreCase))
            {
                await _notificationService.NotifyStatusUpdated(detail.Assignment.CreatedByLanID, lanId, userName, statusName, detail.Assignment.ProjectName ?? "", request.TaskDetailsID);
            }
        }
        catch { }

        // Send completion email to creator
        if (request.Status == 5)
        {
            try
            {
                var creatorAd = _adService.GetUserAndManagerDetails(detail.Assignment.CreatedByLanID ?? "");
                if (creatorAd != null && !string.IsNullOrWhiteSpace(creatorAd.Email))
                {
                    var assigneeName = User.FindFirstValue(ClaimTypes.Name) ?? lanId;
                    var emailModel = new Models.Entities.EmailNotificationModel
                    {
                        AssigneeName = assigneeName,
                        CreatorName = creatorAd.Name,
                        ProjectName = detail.Assignment.ProjectName ?? "",
                        TaskDescription = detail.Assignment.TaskToBeDone ?? "",
                        CompletedDate = DateTime.Now.ToString("dd MMM yyyy"),
                        Remarks = request.Remarks,
                        LinkUrl = $"{_configuration["AppBaseUrl"]}/AssignedTasks/ViewTask/{request.TaskDetailsID}"
                    };
                    _emailService.SendTaskCompleted(creatorAd.Email, emailModel);
                }
            }
            catch { /* Don't fail if email fails */ }
        }

        TempData["SuccessMessage"] = "Status updated successfully!";
        return RedirectToAction("Details", new { id = request.TaskDetailsID });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRevisedDate(int taskDetailsId, DateTime revisedDate)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        try
        {
            using var conn = new Microsoft.Data.SqlClient.SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            using var cmd = new Microsoft.Data.SqlClient.SqlCommand("usp_Update_RevisedDate", conn) { CommandType = System.Data.CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@TaskDetailsID", taskDetailsId);
            cmd.Parameters.AddWithValue("@RevisedDate", revisedDate);
            cmd.Parameters.AddWithValue("@CreatorLanID", lanId);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
            TempData["SuccessMessage"] = "Revised date updated!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error: {ex.Message}";
        }

        return RedirectToAction("Timeline", "CreatedTasks", new { id = taskDetailsId });
    }
}
