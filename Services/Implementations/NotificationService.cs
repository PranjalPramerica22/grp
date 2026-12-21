using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly INotificationDataAccess _dataAccess;

    public NotificationService(INotificationDataAccess dataAccess)
    {
        _dataAccess = dataAccess;
    }

    public async Task<List<Notification>> GetNotifications(string lanId)
    {
        return await _dataAccess.GetNotifications(lanId);
    }

    public async Task<int> GetUnreadCount(string lanId)
    {
        return await _dataAccess.GetUnreadCount(lanId);
    }

    public async Task MarkAsRead(int notificationId, string lanId)
    {
        await _dataAccess.MarkAsRead(notificationId, lanId);
    }

    public async Task MarkAllAsRead(string lanId)
    {
        await _dataAccess.MarkAllAsRead(lanId);
    }

    public async Task NotifyTaskAssigned(string assigneeLanId, string creatorLanId, string creatorName, string taskName, int taskDetailsId)
    {
        var msg = $"{creatorName} assigned you a new task: {Truncate(taskName, 80)}";
        var link = $"/AssignedTasks/ViewTask/{taskDetailsId}";
        await _dataAccess.InsertNotification(assigneeLanId, creatorLanId, msg, link);
    }

    public async Task NotifyStatusUpdated(string creatorLanId, string userLanId, string userName, string statusName, string taskName, int taskDetailsId)
    {
        var msg = $"{userName} changed task status to {statusName}.";
        var link = $"/AssignedTasks/ViewTask/{taskDetailsId}";
        await _dataAccess.InsertNotification(creatorLanId, userLanId, msg, link);
    }

    public async Task NotifyCreatorRemark(string assigneeLanId, string creatorLanId, string creatorName, int taskDetailsId)
    {
        var msg = $"{creatorName} added a remark.";
        var link = $"/AssignedTasks/ViewTask/{taskDetailsId}";
        await _dataAccess.InsertNotification(assigneeLanId, creatorLanId, msg, link);
    }

    public async Task NotifyFinalComplete(string assigneeLanId, string creatorLanId, string creatorName, string taskName)
    {
        var msg = $"{creatorName} marked the task as Final Completed.";
        var link = "/AssignedTasks";
        await _dataAccess.InsertNotification(assigneeLanId, creatorLanId, msg, link);
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
    }
}
