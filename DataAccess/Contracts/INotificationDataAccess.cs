using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Contracts;

public interface INotificationDataAccess
{
    Task<List<Notification>> GetNotifications(string lanId);
    Task<int> GetUnreadCount(string lanId);
    Task MarkAsRead(int notificationId, string lanId);
    Task MarkAllAsRead(string lanId);
    Task InsertNotification(string toLanId, string fromLanId, string message, string? linkUrl);
}
