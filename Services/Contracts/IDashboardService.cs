using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.Services.Contracts;

public interface IDashboardService
{
    Task<DashboardPageModel> GetDashboardData(string lanId);
    Task<List<TaskAssignment>> GetFilteredTasks(string lanId, string filter);
}
