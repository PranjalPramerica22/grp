using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Implementations;

public class DashboardDataAccess : IDashboardDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public DashboardDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DashboardPageModel> GetDashboardCounts(string lanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_DashboardCounts", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        var model = new DashboardPageModel();
        if (await reader.ReadAsync())
        {
            model.CreatedCount = reader.GetInt32(reader.GetOrdinal("CreatedCount"));
            model.AssignedCount = reader.GetInt32(reader.GetOrdinal("AssignedCount"));
            model.PendingCount = reader.GetInt32(reader.GetOrdinal("PendingCount"));
            model.InProgressCount = reader.GetInt32(reader.GetOrdinal("InProgressCount"));
            model.CompletedCount = reader.GetInt32(reader.GetOrdinal("CompletedCount"));
            model.OverdueCount = reader.GetInt32(reader.GetOrdinal("OverdueCount"));
            model.NeedsReviewCount = reader.GetInt32(reader.GetOrdinal("NeedsReviewCount"));
        }

        return model;
    }

    public async Task<List<TaskAssignment>> GetDashboardTasksByFilter(string lanId, string filter)
    {
        var tasks = new List<TaskAssignment>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_DashboardTasksByFilter", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });
        command.Parameters.Add(new SqlParameter("@Filter", SqlDbType.VarChar, 50) { Value = filter });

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
}
