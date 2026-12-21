using TaskTracker.Models.ViewModels;

namespace TaskTracker.Services.Contracts;

public interface ICreatedTaskService
{
    Task<CreatedTaskListModel> GetCreatedTasks(string creatorLanId);
    Task<bool> FinalCompleteTask(int taskMasterId, string creatorLanId);
    Task<TaskDetailPageModel?> GetAssigneeTimeline(int taskDetailsId, string creatorLanId);
    Task AddCreatorRemark(int taskDetailsId, string creatorLanId, string remarks, string? document);
}
