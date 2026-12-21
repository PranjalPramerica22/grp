namespace TaskTracker.Models.Entities;

public class TaskAssignment
{
    public int TaskDetailsID { get; set; }
    public int TaskMasterID { get; set; }
    public string UserLanID { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public int Status { get; set; }
    public string? StatusName { get; set; }
    public DateTime AssignedOn { get; set; }
    public DateTime? UpdatedOn { get; set; }
    public decimal? ActualHours { get; set; }
    public DateTime? RevisedDate { get; set; }

    /// <summary>
    /// All revised dates for this assignment, ordered oldest -> newest.
    /// The last entry is the current revised date; earlier entries are superseded.
    /// </summary>
    public List<DateTime> RevisionHistory { get; set; } = new();

    // Task-level info (joined)
    public string? ProjectName { get; set; }
    public string? TaskToBeDone { get; set; }
    public string? CreatedByLanID { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? PlannedStartDate { get; set; }
    public DateTime? DeadLineDate { get; set; }
    public string? Priority { get; set; }
    public decimal? EstimatedHours { get; set; }
    public int? TaskStatus { get; set; }
    public string? TaskStatusName { get; set; }

    public bool IsOverdue => Status != 5 && Status != 4 && DeadLineDate.HasValue && DeadLineDate.Value.Date < DateTime.Now.Date;
}
