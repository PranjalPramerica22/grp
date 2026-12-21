namespace TaskTracker.Models.Entities;

public class CostSaving
{
    public int CostSavingId { get; set; }
    public string ProjectName { get; set; } = "";
    public string? Description { get; set; }
    public string? Remarks { get; set; }
    public int YearOfSaving { get; set; }
    public DateTime? SavingStartsFrom { get; set; }
    public decimal AmountOfSaving { get; set; }
    public string SavingType { get; set; } = "OneTime"; // OneTime or Recurring
    public string? Recurrence { get; set; }
    public string? Frequency { get; set; } // Monthly, Quarterly, HalfYearly, Yearly
    public DateTime? DateOfRealisation { get; set; }
    public DateTime? ProposedDate { get; set; }
    public string? ProposedProjectDetails { get; set; }
    public string? Period { get; set; } // Q1,Q2,Q3,Q4, Month name, H1/H2, Yearly
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? SubDepartmentId { get; set; }
    public string? SubDepartmentName { get; set; }
    public string? SavedByLanID { get; set; }
    public string? SavedByName { get; set; }
    public string CreatedBy { get; set; } = "";
    public string? CreatedByName { get; set; }
    public DateTime CreatedOn { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedOn { get; set; }
    public bool IsActive { get; set; }
}
