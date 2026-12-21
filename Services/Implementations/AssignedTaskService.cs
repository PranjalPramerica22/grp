using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Requests;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class AssignedTaskService : IAssignedTaskService
{
    private readonly IAssignmentDataAccess _assignmentDataAccess;
    private readonly IRemarkDataAccess _remarkDataAccess;

    public AssignedTaskService(IAssignmentDataAccess assignmentDataAccess, IRemarkDataAccess remarkDataAccess)
    {
        _assignmentDataAccess = assignmentDataAccess;
        _remarkDataAccess = remarkDataAccess;
    }

    public async Task<AssignedTaskListModel> GetAssignedTasks(string userLanId)
    {
        var tasks = await _assignmentDataAccess.GetAssignedTasks(userLanId);
        return new AssignedTaskListModel { Tasks = tasks };
    }

    public async Task<TaskDetailPageModel?> GetTaskDetail(int taskDetailsId)
    {
        var assignment = await _assignmentDataAccess.GetAssignmentDetail(taskDetailsId);
        if (assignment == null)
            return null;

        var remarks = await _remarkDataAccess.GetTaskRemarks(taskDetailsId);

        return new TaskDetailPageModel
        {
            Assignment = assignment,
            Remarks = remarks
        };
    }

    public async Task UpdateStatus(UpdateStatusRequest request, string userLanId)
    {
        await _assignmentDataAccess.UpdateAssignmentStatus(
            request.TaskDetailsID,
            request.Status,
            request.Remarks,
            request.Document,
            userLanId,
            request.ActualHours);
    }
}
