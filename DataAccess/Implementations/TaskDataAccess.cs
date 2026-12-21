using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;
using TaskTracker.Models.ViewModels;

namespace TaskTracker.DataAccess.Implementations;

public class TaskDataAccess : ITaskDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public TaskDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> CreateTask(string projectName, string taskToBeDone, string createdByLanId, DateTime plannedStartDate, DateTime deadlineDate, string priority, decimal? estimatedHours)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Create_Task", connection);
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(new SqlParameter("@ProjectName", SqlDbType.VarChar, 200) { Value = projectName });
        command.Parameters.Add(new SqlParameter("@Task", SqlDbType.VarChar, -1) { Value = taskToBeDone });
        command.Parameters.Add(new SqlParameter("@CreatedBy", SqlDbType.VarChar, 50) { Value = createdByLanId });
        command.Parameters.Add(new SqlParameter("@PlannedStartDate", SqlDbType.DateTime) { Value = plannedStartDate });
        command.Parameters.Add(new SqlParameter("@Deadline", SqlDbType.DateTime) { Value = deadlineDate });
        command.Parameters.Add(new SqlParameter("@Priority", SqlDbType.VarChar, 20) { Value = priority });
        command.Parameters.Add(new SqlParameter("@Hours", SqlDbType.Decimal) { Value = (object?)estimatedHours ?? DBNull.Value });

        var outputParam = new SqlParameter("@TaskMasterID", SqlDbType.Int) { Direction = ParameterDirection.Output };
        command.Parameters.Add(outputParam);

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();

        return (int)outputParam.Value;
    }

    public async Task<List<CreatedTaskViewModel>> GetCreatedTasks(string creatorLanId)
    {
        var tasks = new List<CreatedTaskViewModel>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_CreatedTasks", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@CreatorLanID", SqlDbType.VarChar, 50) { Value = creatorLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        // First result set: Tasks
        while (await reader.ReadAsync())
        {
            tasks.Add(new CreatedTaskViewModel
            {
                TaskMasterID = reader.GetInt32(reader.GetOrdinal("TaskMasterID")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
                TaskToBeDone = reader.GetString(reader.GetOrdinal("TaskToBeDone")),
                PlannedStartDate = reader.IsDBNull(reader.GetOrdinal("PlannedStartDate")) ? null : reader.GetDateTime(reader.GetOrdinal("PlannedStartDate")),
                DeadLineDate = reader.GetDateTime(reader.GetOrdinal("DeadLineDate")),
                Priority = reader.GetString(reader.GetOrdinal("Priority")),
                EstimatedHours = reader.IsDBNull(reader.GetOrdinal("EstimatedHours")) ? null : reader.GetDecimal(reader.GetOrdinal("EstimatedHours")),
                Status = reader.GetInt32(reader.GetOrdinal("Status")),
                StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName")) ? null : reader.GetString(reader.GetOrdinal("StatusName")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn")),
                CompletedOn = reader.IsDBNull(reader.GetOrdinal("CompletedOn")) ? null : reader.GetDateTime(reader.GetOrdinal("CompletedOn"))
            });
        }

        // Second result set: Assignees
        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                var taskMasterId = reader.GetInt32(reader.GetOrdinal("TaskMasterID"));
                var task = tasks.FirstOrDefault(t => t.TaskMasterID == taskMasterId);
                if (task != null)
                {
                    task.Assignees.Add(new TaskAssignment
                    {
                        TaskDetailsID = reader.GetInt32(reader.GetOrdinal("TaskDetailsID")),
                        TaskMasterID = taskMasterId,
                        UserLanID = reader.GetString(reader.GetOrdinal("UserLanID")),
                        UserName = reader.IsDBNull(reader.GetOrdinal("UserName")) ? null : reader.GetString(reader.GetOrdinal("UserName")),
                        Status = reader.GetInt32(reader.GetOrdinal("Status")),
                        StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName")) ? null : reader.GetString(reader.GetOrdinal("StatusName")),
                        RevisedDate = reader.IsDBNull(reader.GetOrdinal("RevisedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("RevisedDate")),
                        RevisionHistory = AssignmentDataAccess.ParseRevisionHistory(reader)
                    });
                }
            }
        }

        return tasks;
    }

    public async Task<bool> CompleteTask(int taskMasterId, string creatorLanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Complete_Task", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskMasterID", SqlDbType.Int) { Value = taskMasterId });
        command.Parameters.Add(new SqlParameter("@CreatorLanID", SqlDbType.VarChar, 50) { Value = creatorLanId });

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result != null && Convert.ToBoolean(result);
    }
}
