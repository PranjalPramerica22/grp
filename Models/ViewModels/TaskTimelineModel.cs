using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class TaskTimelineModel
{
    public TaskAssignment Assignment { get; set; } = new();
    public List<TaskRemark> Remarks { get; set; } = new();
    public string MemberName { get; set; } = string.Empty;
}
