using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Contracts;

public interface IAssignmentDataAccess
{
    Task<int> CreateAssignment(int taskMasterId, string userLanId, string assignedByLanId);
    Task<List<TaskAssignment>> GetAssignedTasks(string userLanId);
    Task<TaskAssignment?> GetAssignmentDetail(int taskDetailsId);
    Task<TaskAssignment?> GetAssignmentDetailForCreator(int taskDetailsId, string creatorLanId);
    Task UpdateAssignmentStatus(int taskDetailsId, int status, string remarks, string? document, string userLanId, decimal? actualHours = null);
}
