using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Infrastructure;

/// <summary>
/// Sets ViewBag.NotificationCount on every request for the bell badge.
/// </summary>
public class NotificationCountFilter : IAsyncActionFilter
{
    private readonly INotificationService _notificationService;

    public NotificationCountFilter(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            var lanId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(lanId))
            {
                try
                {
                    var count = await _notificationService.GetUnreadCount(lanId);
                    if (context.Controller is Controller controller)
                    {
                        controller.ViewBag.NotificationCount = count;
                    }
                }
                catch
                {
                    // Don't break the page if notification count fails
                }
            }
        }

        await next();
    }
}
