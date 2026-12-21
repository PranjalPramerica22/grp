using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Contracts;

public interface ICostSavingDataAccess
{
    Task Insert(CostSaving model, string createdBy);
    Task Update(CostSaving model, string updatedBy);
    Task<List<CostSaving>> GetMySavings(string lanId);
    Task<List<CostSaving>> GetAllSavings();
    Task<CostSaving?> GetById(int id);
    Task<List<(int Id, string Name)>> GetDepartments();
    Task<List<(int Id, string Name)>> GetSubDepartments(int departmentId);
}
