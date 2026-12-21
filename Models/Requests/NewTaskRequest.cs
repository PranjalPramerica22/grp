using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Models.Requests;

public class NewTaskRequest
{
    [Required(ErrorMessage = "Project name is required")]
    [StringLength(200)]
    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Task description is required")]
    public string TaskToBeDone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Planned Start Date is required")]
    public DateTime PlannedStartDate { get; set; }

    [Required(ErrorMessage = "Planned End Date is required")]
    public DateTime DeadLineDate { get; set; }

    [Required(ErrorMessage = "Priority is required")]
    public string Priority { get; set; } = string.Empty;

    public decimal? EstimatedHours { get; set; }

    [Required(ErrorMessage = "At least one assignee is required")]
    public List<string> AssigneeLanIDs { get; set; } = new();
}
