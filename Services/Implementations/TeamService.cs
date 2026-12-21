using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class TeamService : ITeamService
{
    private readonly ITeamDataAccess _teamDataAccess;
    private readonly IEmployeeDataAccess _employeeDataAccess;
    private readonly IAssignmentDataAccess _assignmentDataAccess;
    private readonly IRemarkDataAccess _remarkDataAccess;

    public TeamService(
        ITeamDataAccess teamDataAccess,
        IEmployeeDataAccess employeeDataAccess,
        IAssignmentDataAccess assignmentDataAccess,
        IRemarkDataAccess remarkDataAccess)
    {
        _teamDataAccess = teamDataAccess;
        _employeeDataAccess = employeeDataAccess;
        _assignmentDataAccess = assignmentDataAccess;
        _remarkDataAccess = remarkDataAccess;
    }

    public async Task<TeamListModel> GetTeamMembers(string managerLanId)
    {
        var members = await _teamDataAccess.GetTeamMembers(managerLanId);
        return new TeamListModel
        {
            Members = members.Select(m => new TeamMemberSummary
            {
                LanID = m.LanID,
                EmployeeName = m.EmployeeName,
                Email = m.Email,
                Designation = m.Designation,
                Department = m.Department
            }).ToList()
        };
    }

    /// <summary>
    /// Gets member task counts from DB + all tasks for the member.
    /// </summary>
    public async Task<TeamMemberTasksModel> GetMemberTasksWithCounts(string memberLanId, string memberName)
    {
        var allTasks = await _assignmentDataAccess.GetAssignedTasks(memberLanId);

        return new TeamMemberTasksModel
        {
            MemberLanID = memberLanId,
            MemberName = memberName,
            AllCount = allTasks.Count,
            PendingCount = allTasks.Count(t => t.Status is 1 or 2 or 3),
            CompletedCount = allTasks.Count(t => t.Status == 5),
            Tasks = allTasks
        };
    }

    /// <summary>
    /// Gets filtered tasks for a member (pending/completed/all).
    /// </summary>
    public async Task<List<TaskAssignment>> GetMemberFilteredTasks(string memberLanId, string filter)
    {
        var allTasks = await _assignmentDataAccess.GetAssignedTasks(memberLanId);

        return filter?.ToLower() switch
        {
            "pending" => allTasks.Where(t => t.Status is 1 or 2 or 3).ToList(),
            "completed" => allTasks.Where(t => t.Status == 5).ToList(),
            _ => allTasks
        };
    }

    public async Task<TeamMemberTasksModel?> GetMemberTasks(string memberLanId, string managerLanId)
    {
        var employee = await _employeeDataAccess.GetEmployeeByLanId(memberLanId);
        if (employee == null)
            return null;

        var tasks = await _assignmentDataAccess.GetAssignedTasks(memberLanId);

        return new TeamMemberTasksModel
        {
            MemberLanID = memberLanId,
            MemberName = employee.EmployeeName,
            AllCount = tasks.Count,
            PendingCount = tasks.Count(t => t.Status is 1 or 2 or 3),
            CompletedCount = tasks.Count(t => t.Status == 5),
            Tasks = tasks
        };
    }

    public async Task<TaskTimelineModel?> GetMemberTaskTimeline(int taskDetailsId, string managerLanId)
    {
        var assignment = await _assignmentDataAccess.GetAssignmentDetail(taskDetailsId);
        if (assignment == null)
            return null;

        var remarks = await _remarkDataAccess.GetTaskRemarks(taskDetailsId);

        return new TaskTimelineModel
        {
            Assignment = assignment,
            Remarks = remarks,
            MemberName = assignment.UserName ?? ""
        };
    }
}
