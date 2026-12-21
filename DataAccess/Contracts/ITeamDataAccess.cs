using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Contracts;

public interface ITeamDataAccess
{
    Task<List<TeamMemberSummary>> GetTeamMembers(string managerLanId);
    Task<List<TaskAssignment>> GetMemberTasks(string memberLanId, string managerLanId);
    Task<List<TaskRemark>> GetMemberTaskTimeline(int taskDetailsId, string managerLanId);
}
