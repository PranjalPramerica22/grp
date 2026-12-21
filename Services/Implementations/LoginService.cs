using TaskTracker.DataAccess.Contracts;
using TaskTracker.Infrastructure;
using TaskTracker.Models.Entities;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class LoginService : ILoginService
{
    private readonly IEmployeeDataAccess _employeeDataAccess;
    private readonly ActiveDirectoryAuthenticator _adAuthenticator;

    public LoginService(IEmployeeDataAccess employeeDataAccess, ActiveDirectoryAuthenticator adAuthenticator)
    {
        _employeeDataAccess = employeeDataAccess;
        _adAuthenticator = adAuthenticator;
    }

    public async Task<Employee?> ValidateEmployeeByLanId(string lanId)
    {
        lanId = NormalizeLanId(lanId);
        var employee = await _employeeDataAccess.GetEmployeeByLanId(lanId);
        if (employee == null || !employee.IsActive)
            return null;

        return employee;
    }

    /// <summary>
    /// Validates LAN ID + Password against database (EmployeeMaster.Password column).
    /// Returns the employee if valid, null if invalid.
    /// </summary>
    public async Task<Employee?> ValidateByCredentials(string lanId, string password)
    {
        lanId = NormalizeLanId(lanId);
        return await _employeeDataAccess.ValidateCredentials(lanId, password);
    }

    public bool ValidateActiveDirectoryCredentials(string lanId, string password)
    {
        return _adAuthenticator.ValidateCredentials(lanId, password);
    }

    public async Task<bool> HasDirectReports(string lanId)
    {
        lanId = NormalizeLanId(lanId);
        return await _employeeDataAccess.HasDirectReports(lanId);
    }

    public string GetMachineLanID()
    {
        var windowsIdentity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var fullName = windowsIdentity?.Name ?? Environment.UserName;
        return NormalizeLanId(fullName);
    }

    private static string NormalizeLanId(string lanId)
    {
        if (string.IsNullOrWhiteSpace(lanId))
            return "";

        if (lanId.Contains('\\'))
            return lanId.Split('\\').Last();

        if (lanId.Contains('/'))
            return lanId.Split('/').Last();

        return lanId.Trim();
    }
}
