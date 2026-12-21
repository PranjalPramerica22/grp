namespace TaskTracker.Models.Entities;

public class TaskItem
{
    public int TaskMasterID { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string TaskToBeDone { get; set; } = string.Empty;
    public string CreatedByLanID { get; set; } = string.Empty;
    public string? CreatedByName { get; set; }
    public DateTime? PlannedStartDate { get; set; }
    public DateTime DeadLineDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public decimal? EstimatedHours { get; set; }
    public int Status { get; set; }
    public string? StatusName { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? UpdatedOn { get; set; }
    public DateTime? CompletedOn { get; set; }
    public bool IsOverdue => Status != 5 && Status != 4 && DeadLineDate < DateTime.Now.Date;
}
