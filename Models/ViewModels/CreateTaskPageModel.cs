using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class CreateTaskPageModel
{
    public List<Employee> AvailableEmployees { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
