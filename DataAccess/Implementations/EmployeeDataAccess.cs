using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Implementations;

public class EmployeeDataAccess : IEmployeeDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public EmployeeDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Employee?> GetEmployeeByLanId(string lanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_EmployeeByLanId", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Employee
            {
                EmployeeId = reader.GetInt32(reader.GetOrdinal("EmployeeId")),
                LanID = reader.GetString(reader.GetOrdinal("LanID")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                Designation = reader.IsDBNull(reader.GetOrdinal("Designation")) ? null : reader.GetString(reader.GetOrdinal("Designation")),
                Department = reader.IsDBNull(reader.GetOrdinal("Department")) ? null : reader.GetString(reader.GetOrdinal("Department")),
                ManagerLanID = reader.IsDBNull(reader.GetOrdinal("ManagerLanID")) ? null : reader.GetString(reader.GetOrdinal("ManagerLanID")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            };
        }

        return null;
    }

    public async Task<bool> HasDirectReports(string lanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Check_HasDirectReports", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result != null && Convert.ToBoolean(result);
    }

    public async Task<Employee?> ValidateCredentials(string lanId, string password)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Validate_Credentials", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });
        command.Parameters.Add(new SqlParameter("@Password", SqlDbType.VarChar, 200) { Value = password });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Employee
            {
                EmployeeId = reader.GetInt32(reader.GetOrdinal("EmployeeId")),
                LanID = reader.GetString(reader.GetOrdinal("LanID")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                Designation = reader.IsDBNull(reader.GetOrdinal("Designation")) ? null : reader.GetString(reader.GetOrdinal("Designation")),
                Department = reader.IsDBNull(reader.GetOrdinal("Department")) ? null : reader.GetString(reader.GetOrdinal("Department")),
                ManagerLanID = reader.IsDBNull(reader.GetOrdinal("ManagerLanID")) ? null : reader.GetString(reader.GetOrdinal("ManagerLanID")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            };
        }

        return null;
    }

    public async Task<List<Employee>> GetEmployeesForAssignment(string managerLanId)
    {
        var employees = new List<Employee>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_EmployeesForAssignment", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@ManagerLanID", SqlDbType.VarChar, 50) { Value = managerLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            employees.Add(new Employee
            {
                EmployeeId = reader.GetInt32(reader.GetOrdinal("EmployeeId")),
                LanID = reader.GetString(reader.GetOrdinal("LanID")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                Designation = reader.IsDBNull(reader.GetOrdinal("Designation")) ? null : reader.GetString(reader.GetOrdinal("Designation")),
                Department = reader.IsDBNull(reader.GetOrdinal("Department")) ? null : reader.GetString(reader.GetOrdinal("Department"))
            });
        }

        return employees;
    }

    public async Task InsertEmployee(Employee employee)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Insert_Employee", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = employee.LanID });
        command.Parameters.Add(new SqlParameter("@EmployeeName", SqlDbType.VarChar, 200) { Value = employee.EmployeeName });
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.VarChar, 200) { Value = (object?)employee.Email ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@Designation", SqlDbType.VarChar, 100) { Value = (object?)employee.Designation ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@Department", SqlDbType.VarChar, 100) { Value = (object?)employee.Department ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@ManagerLanID", SqlDbType.VarChar, 50) { Value = (object?)employee.ManagerLanID ?? DBNull.Value });

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
