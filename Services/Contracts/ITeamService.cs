using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.Services.Contracts;

public interface ITeamService
{
    Task<TeamListModel> GetTeamMembers(string managerLanId);
    Task<TeamMemberTasksModel> GetMemberTasksWithCounts(string memberLanId, string memberName);
    Task<List<TaskAssignment>> GetMemberFilteredTasks(string memberLanId, string filter);
    Task<TeamMemberTasksModel?> GetMemberTasks(string memberLanId, string managerLanId);
    Task<TaskTimelineModel?> GetMemberTaskTimeline(int taskDetailsId, string managerLanId);
}
