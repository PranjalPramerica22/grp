using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class CreatedTaskListModel
{
    public List<CreatedTaskViewModel> Tasks { get; set; } = new();
}

public class CreatedTaskViewModel
{
    public int TaskMasterID { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string TaskToBeDone { get; set; } = string.Empty;
    public DateTime? PlannedStartDate { get; set; }
    public DateTime DeadLineDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public decimal? EstimatedHours { get; set; }
    public int Status { get; set; }
    public string? StatusName { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? CompletedOn { get; set; }
    public List<TaskAssignment> Assignees { get; set; } = new();
    public bool AllAssigneesCompleted => Assignees.Count > 0 && Assignees.All(a => a.Status == 5);
    public bool IsOverdue => Status != 5 && Status != 4 && DeadLineDate < DateTime.Now;
}
