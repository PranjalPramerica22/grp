namespace TaskTracker.Models.ViewModels;

public class TeamListModel
{
    public List<TeamMemberSummary> Members { get; set; } = new();
}

public class TeamMemberSummary
{
    public string LanID { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Designation { get; set; }
    public string? Department { get; set; }
}
