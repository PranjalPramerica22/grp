namespace TaskTracker.Models.Entities;

public class Notification
{
    public int NotificationId { get; set; }
    public string ToLanID { get; set; } = string.Empty;
    public string FromLanID { get; set; } = string.Empty;
    public string? FromName { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedOn { get; set; }

    public string TimeAgo
    {
        get
        {
            var diff = DateTime.Now - CreatedOn;
            if (diff.TotalMinutes < 1) return "just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
            if (diff.TotalDays < 7) return $"{(int)diff.TotalDays}d ago";
            return CreatedOn.ToString("dd-MMM");
        }
    }
}
