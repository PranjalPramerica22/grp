namespace TaskTracker.Models.Entities;

public class TaskRemark
{
    public int TaskDetailsTrailId { get; set; }
    public int TaskDetailsID { get; set; }
    public string UserLanID { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public int Status { get; set; }
    public string? StatusName { get; set; }
    public string Remarks { get; set; } = string.Empty;
    public string? Document { get; set; }
    public DateTime CreatedOn { get; set; }
}
