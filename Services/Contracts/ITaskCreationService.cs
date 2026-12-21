using TaskTracker.Models.Entities;
using TaskTracker.Models.Requests;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.Services.Contracts;

public interface ITaskCreationService
{
    Task<CreateTaskPageModel> GetCreateTaskPage(string currentUserLanId);
    Task<int> CreateNewTask(NewTaskRequest request, string createdByLanId);
}
