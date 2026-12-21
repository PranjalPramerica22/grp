using TaskTracker.Models.Entities;

namespace TaskTracker.Models.ViewModels;

public class DashboardPageModel
{
    public int CreatedCount { get; set; }
    public int AssignedCount { get; set; }
    public int PendingCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
    public int OverdueCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public List<TaskAssignment> FilteredTasks { get; set; } = new();
    public string CurrentFilter { get; set; } = "all";
}
