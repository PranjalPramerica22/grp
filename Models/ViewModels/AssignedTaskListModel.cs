using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class AssignedTaskListModel
{
    public List<TaskAssignment> Tasks { get; set; } = new();
}
