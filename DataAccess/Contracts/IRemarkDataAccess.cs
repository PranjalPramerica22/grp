using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Contracts;

public interface IRemarkDataAccess
{
    Task<List<TaskRemark>> GetTaskRemarks(int taskDetailsId);
    Task AddCreatorRemark(int taskDetailsId, string creatorLanId, string remarks, string? document);
}
