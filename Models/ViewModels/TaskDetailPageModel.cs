using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class TaskDetailPageModel
{
    public TaskAssignment Assignment { get; set; } = new();
    public List<TaskRemark> Remarks { get; set; } = new();
    public bool IsCompleted => Assignment.Status == 5;
    public bool IsReadOnly { get; set; }
}
