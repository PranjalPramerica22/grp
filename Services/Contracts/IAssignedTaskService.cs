using TaskTracker.Models.Entities;
using TaskTracker.Models.Requests;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.Services.Contracts;

public interface IAssignedTaskService
{
    Task<AssignedTaskListModel> GetAssignedTasks(string userLanId);
    Task<TaskDetailPageModel?> GetTaskDetail(int taskDetailsId);
    Task UpdateStatus(UpdateStatusRequest request, string userLanId);
}
