using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class CreatedTaskService : ICreatedTaskService
{
    private readonly ITaskDataAccess _taskDataAccess;
    private readonly IAssignmentDataAccess _assignmentDataAccess;
    private readonly IRemarkDataAccess _remarkDataAccess;

    public CreatedTaskService(
        ITaskDataAccess taskDataAccess,
        IAssignmentDataAccess assignmentDataAccess,
        IRemarkDataAccess remarkDataAccess)
    {
        _taskDataAccess = taskDataAccess;
        _assignmentDataAccess = assignmentDataAccess;
        _remarkDataAccess = remarkDataAccess;
    }

    public async Task<CreatedTaskListModel> GetCreatedTasks(string creatorLanId)
    {
        var tasks = await _taskDataAccess.GetCreatedTasks(creatorLanId);
        return new CreatedTaskListModel { Tasks = tasks };
    }

    public async Task<bool> FinalCompleteTask(int taskMasterId, string creatorLanId)
    {
        return await _taskDataAccess.CompleteTask(taskMasterId, creatorLanId);
    }

    /// <summary>
    /// Returns the assignee's timeline for a task created by the given creator.
    /// Validates that the task was created by the requesting user.
    /// </summary>
    public async Task<TaskDetailPageModel?> GetAssigneeTimeline(int taskDetailsId, string creatorLanId)
    {
        // Get assignment detail - SP validates creator ownership
        var assignment = await _assignmentDataAccess.GetAssignmentDetailForCreator(taskDetailsId, creatorLanId);
        if (assignment == null)
            return null;

        var remarks = await _remarkDataAccess.GetTaskRemarks(taskDetailsId);

        return new TaskDetailPageModel
        {
            Assignment = assignment,
            Remarks = remarks
        };
    }

    public async Task AddCreatorRemark(int taskDetailsId, string creatorLanId, string remarks, string? document)
    {
        await _remarkDataAccess.AddCreatorRemark(taskDetailsId, creatorLanId, remarks, document);
    }
}
