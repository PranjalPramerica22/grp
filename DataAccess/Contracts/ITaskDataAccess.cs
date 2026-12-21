using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Contracts;

public interface ITaskDataAccess
{
    Task<int> CreateTask(string projectName, string taskToBeDone, string createdByLanId, DateTime plannedStartDate, DateTime deadlineDate, string priority, decimal? estimatedHours);
    Task<List<CreatedTaskViewModel>> GetCreatedTasks(string creatorLanId);
    Task<bool> CompleteTask(int taskMasterId, string creatorLanId);
}
