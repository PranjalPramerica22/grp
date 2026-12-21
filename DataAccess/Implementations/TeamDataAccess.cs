using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Implementations;

public class TeamDataAccess : ITeamDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public TeamDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<TeamMemberSummary>> GetTeamMembers(string managerLanId)
    {
        var members = new List<TeamMemberSummary>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_TeamMembers", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@ManagerLanID", SqlDbType.VarChar, 50) { Value = managerLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            members.Add(new TeamMemberSummary
            {
                LanID = reader.GetString(reader.GetOrdinal("LanID")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                Designation = reader.IsDBNull(reader.GetOrdinal("Designation")) ? null : reader.GetString(reader.GetOrdinal("Designation")),
                Department = reader.IsDBNull(reader.GetOrdinal("Department")) ? null : reader.GetString(reader.GetOrdinal("Department"))
            });
        }

        return members;
    }

    public async Task<List<TaskAssignment>> GetMemberTasks(string memberLanId, string managerLanId)
    {
        var tasks = new List<TaskAssignment>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_MemberTasks", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@MemberLanID", SqlDbType.VarChar, 50) { Value = memberLanId });
        command.Parameters.Add(new SqlParameter("@ManagerLanID", SqlDbType.VarChar, 50) { Value = managerLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            tasks.Add(new TaskAssignment
            {
                TaskDetailsID = reader.GetInt32(reader.GetOrdinal("TaskDetailsID")),
                TaskMasterID = reader.GetInt32(reader.GetOrdinal("TaskMasterID")),
                UserLanID = reader.GetString(reader.GetOrdinal("UserLanID")),
                UserName = reader.IsDBNull(reader.GetOrdinal("UserName")) ? null : reader.GetString(reader.GetOrdinal("UserName")),
                Status = reader.GetInt32(reader.GetOrdinal("Status")),
                StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName")) ? null : reader.GetString(reader.GetOrdinal("StatusName")),
                AssignedOn = reader.GetDateTime(reader.GetOrdinal("AssignedOn")),
                ProjectName = reader.IsDBNull(reader.GetOrdinal("ProjectName")) ? null : reader.GetString(reader.GetOrdinal("ProjectName")),
                TaskToBeDone = reader.IsDBNull(reader.GetOrdinal("TaskToBeDone")) ? null : reader.GetString(reader.GetOrdinal("TaskToBeDone")),
                DeadLineDate = reader.IsDBNull(reader.GetOrdinal("DeadLineDate")) ? null : reader.GetDateTime(reader.GetOrdinal("DeadLineDate")),
                Priority = reader.IsDBNull(reader.GetOrdinal("Priority")) ? null : reader.GetString(reader.GetOrdinal("Priority"))
            });
        }

        return tasks;
    }

    public async Task<List<TaskRemark>> GetMemberTaskTimeline(int taskDetailsId, string managerLanId)
    {
        var remarks = new List<TaskRemark>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_MemberTaskTimeline", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });
        command.Parameters.Add(new SqlParameter("@ManagerLanID", SqlDbType.VarChar, 50) { Value = managerLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            remarks.Add(new TaskRemark
            {
                TaskDetailsTrailId = reader.GetInt32(reader.GetOrdinal("TaskDetailsTrailId")),
                TaskDetailsID = reader.GetInt32(reader.GetOrdinal("TaskDetailsID")),
                UserLanID = reader.GetString(reader.GetOrdinal("UserLanID")),
                UserName = reader.IsDBNull(reader.GetOrdinal("UserName")) ? null : reader.GetString(reader.GetOrdinal("UserName")),
                Status = reader.GetInt32(reader.GetOrdinal("Status")),
                StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName")) ? null : reader.GetString(reader.GetOrdinal("StatusName")),
                Remarks = reader.GetString(reader.GetOrdinal("Remarks")),
                Document = reader.IsDBNull(reader.GetOrdinal("Document")) ? null : reader.GetString(reader.GetOrdinal("Document")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            });
        }

        return remarks;
    }
}
