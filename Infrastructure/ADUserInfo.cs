namespace TaskTracker.Infrastructure;

/// <summary>
/// Represents user details retrieved from Active Directory.
/// </summary>
public class ADUserInfo
{
    public string LanID { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Designation { get; set; } = "";
    public string EmployeeID { get; set; } = "";
    public string Department { get; set; } = "";
    public string Company { get; set; } = "";

    // Manager details
    public string ManagerLanID { get; set; } = "";
    public string ManagerName { get; set; } = "";
    public string ManagerEmail { get; set; } = "";
    public string ManagerDesignation { get; set; } = "";
    public string ManagerEmployeeID { get; set; } = "";
    public string ManagerDepartment { get; set; } = "";
    public string ManagerCompany { get; set; } = "";

    public bool IsFromCache { get; set; }
}
