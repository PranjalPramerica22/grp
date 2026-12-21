using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Authorize]
public class NotificationController : Controller
{
    private readonly INotificationService _notificationService;

    public NotificationController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var notifications = await _notificationService.GetNotifications(lanId);
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await _notificationService.MarkAsRead(id, lanId);
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var lanId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await _notificationService.MarkAllAsRead(lanId);
        return RedirectToAction("Index");
    }
}
