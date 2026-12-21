using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Contracts;

public interface IEmployeeDataAccess
{
    Task<Employee?> GetEmployeeByLanId(string lanId);
    Task<Employee?> ValidateCredentials(string lanId, string password);
    Task<bool> HasDirectReports(string lanId);
    Task<List<Employee>> GetEmployeesForAssignment(string managerLanId);
    Task InsertEmployee(Employee employee);
}
