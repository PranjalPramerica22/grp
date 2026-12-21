using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly IDashboardDataAccess _dashboardDataAccess;

    public DashboardService(IDashboardDataAccess dashboardDataAccess)
    {
        _dashboardDataAccess = dashboardDataAccess;
    }

    public async Task<DashboardPageModel> GetDashboardData(string lanId)
    {
        return await _dashboardDataAccess.GetDashboardCounts(lanId);
    }

    public async Task<List<TaskAssignment>> GetFilteredTasks(string lanId, string filter)
    {
        return await _dashboardDataAccess.GetDashboardTasksByFilter(lanId, filter);
    }
}
