using TaskTracker.Models.Entities;

namespace TaskTracker.Services.Contracts;

public interface ILoginService
{
    Task<Employee?> ValidateEmployeeByLanId(string lanId);
    Task<Employee?> ValidateByCredentials(string lanId, string password);
    bool ValidateActiveDirectoryCredentials(string lanId, string password);
    Task<bool> HasDirectReports(string lanId);
    string GetMachineLanID();
}
