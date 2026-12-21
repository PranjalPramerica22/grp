using TaskTracker.Models.Entities;

namespace TaskTracker.Services.Contracts;

public interface INotificationService
{
    Task<List<Notification>> GetNotifications(string lanId);
    Task<int> GetUnreadCount(string lanId);
    Task MarkAsRead(int notificationId, string lanId);
    Task MarkAllAsRead(string lanId);
    Task NotifyTaskAssigned(string assigneeLanId, string creatorLanId, string creatorName, string taskName, int taskDetailsId);
    Task NotifyStatusUpdated(string creatorLanId, string userLanId, string userName, string statusName, string taskName, int taskDetailsId);
    Task NotifyCreatorRemark(string assigneeLanId, string creatorLanId, string creatorName, int taskDetailsId);
    Task NotifyFinalComplete(string assigneeLanId, string creatorLanId, string creatorName, string taskName);
}
