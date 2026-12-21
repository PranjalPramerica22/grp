namespace TaskTracker.Models.Entities;

public class Employee
{
    public int EmployeeId { get; set; }
    public string LanID { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Designation { get; set; }
    public string? Department { get; set; }
    public string? ManagerLanID { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedOn { get; set; }
}
