using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class TeamMemberTasksModel
{
    public string MemberLanID { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public int PendingCount { get; set; }
    public int CompletedCount { get; set; }
    public int AllCount { get; set; }
    public List<TaskAssignment> Tasks { get; set; } = new();
}
