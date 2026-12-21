using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Contracts;

public interface IDashboardDataAccess
{
    Task<DashboardPageModel> GetDashboardCounts(string lanId);
    Task<List<TaskAssignment>> GetDashboardTasksByFilter(string lanId, string filter);
}
