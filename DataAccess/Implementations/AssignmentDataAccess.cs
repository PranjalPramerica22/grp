using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Implementations;

public class AssignmentDataAccess : IAssignmentDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public AssignmentDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> CreateAssignment(int taskMasterId, string userLanId, string assignedByLanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Create_Assignment", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskMasterID", SqlDbType.Int) { Value = taskMasterId });
        command.Parameters.Add(new SqlParameter("@UserLanID", SqlDbType.VarChar, 50) { Value = userLanId });
        command.Parameters.Add(new SqlParameter("@AssignedBy", SqlDbType.VarChar, 50) { Value = assignedByLanId });

        var outputParam = new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
        command.Parameters.Add(outputParam);

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();

        return (int)outputParam.Value;
    }

    public async Task<List<TaskAssignment>> GetAssignedTasks(string userLanId)
    {
        var tasks = new List<TaskAssignment>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_AssignedTasks", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@UserLanID", SqlDbType.VarChar, 50) { Value = userLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            tasks.Add(MapAssignment(reader));
        }

        return tasks;
    }

    public async Task<TaskAssignment?> GetAssignmentDetail(int taskDetailsId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_AssignmentDetail", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return MapAssignment(reader);
        }

        return null;
    }

    /// <summary>
    /// Gets assignment detail only if the requesting user is the creator of the parent task.
    /// Used by creators to view assignee progress (read-only).
    /// </summary>
    public async Task<TaskAssignment?> GetAssignmentDetailForCreator(int taskDetailsId, string creatorLanId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_AssignmentDetailForCreator", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });
        command.Parameters.Add(new SqlParameter("@CreatorLanID", SqlDbType.VarChar, 50) { Value = creatorLanId });

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return MapAssignment(reader);
        }

        return null;
    }

    public async Task UpdateAssignmentStatus(int taskDetailsId, int status, string remarks, string? document, string userLanId, decimal? actualHours = null)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Update_AssignmentStatus", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });
        command.Parameters.Add(new SqlParameter("@Status", SqlDbType.Int) { Value = status });
        command.Parameters.Add(new SqlParameter("@Remarks", SqlDbType.VarChar, -1) { Value = remarks });
        command.Parameters.Add(new SqlParameter("@Document", SqlDbType.VarChar, 500) { Value = (object?)document ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@UserLanID", SqlDbType.VarChar, 50) { Value = userLanId });
        command.Parameters.Add(new SqlParameter("@ActualHours", SqlDbType.Decimal) { Value = (object?)actualHours ?? DBNull.Value });

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    private static TaskAssignment MapAssignment(System.Data.Common.DbDataReader reader)
    {
        return new TaskAssignment
        {
            TaskDetailsID = reader.GetInt32(reader.GetOrdinal("TaskDetailsID")),
            TaskMasterID = reader.GetInt32(reader.GetOrdinal("TaskMasterID")),
            UserLanID = reader.GetString(reader.GetOrdinal("UserLanID")),
            UserName = reader.IsDBNull(reader.GetOrdinal("UserName")) ? null : reader.GetString(reader.GetOrdinal("UserName")),
            Status = reader.GetInt32(reader.GetOrdinal("Status")),
            StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName")) ? null : reader.GetString(reader.GetOrdinal("StatusName")),
            AssignedOn = reader.GetDateTime(reader.GetOrdinal("AssignedOn")),
            UpdatedOn = reader.IsDBNull(reader.GetOrdinal("UpdatedOn")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedOn")),
            ActualHours = reader.IsDBNull(reader.GetOrdinal("ActualHours")) ? null : reader.GetDecimal(reader.GetOrdinal("ActualHours")),
            RevisedDate = reader.IsDBNull(reader.GetOrdinal("RevisedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("RevisedDate")),
            RevisionHistory = ParseRevisionHistory(reader),
            ProjectName = reader.IsDBNull(reader.GetOrdinal("ProjectName")) ? null : reader.GetString(reader.GetOrdinal("ProjectName")),
            TaskToBeDone = reader.IsDBNull(reader.GetOrdinal("TaskToBeDone")) ? null : reader.GetString(reader.GetOrdinal("TaskToBeDone")),
            CreatedByLanID = reader.IsDBNull(reader.GetOrdinal("CreatedByLanID")) ? null : reader.GetString(reader.GetOrdinal("CreatedByLanID")),
            CreatedByName = reader.IsDBNull(reader.GetOrdinal("CreatedByName")) ? null : reader.GetString(reader.GetOrdinal("CreatedByName")),
            PlannedStartDate = reader.IsDBNull(reader.GetOrdinal("PlannedStartDate")) ? null : reader.GetDateTime(reader.GetOrdinal("PlannedStartDate")),
            DeadLineDate = reader.IsDBNull(reader.GetOrdinal("DeadLineDate")) ? null : reader.GetDateTime(reader.GetOrdinal("DeadLineDate")),
            Priority = reader.IsDBNull(reader.GetOrdinal("Priority")) ? null : reader.GetString(reader.GetOrdinal("Priority")),
            EstimatedHours = reader.IsDBNull(reader.GetOrdinal("EstimatedHours")) ? null : reader.GetDecimal(reader.GetOrdinal("EstimatedHours"))
        };
    }

    /// <summary>
    /// Parses the pipe-delimited RevisionHistory column (ISO-8601 dates, oldest -> newest) into a list.
    /// Returns an empty list when the column is absent or null.
    /// </summary>
    internal static List<DateTime> ParseRevisionHistory(System.Data.Common.DbDataReader reader)
    {
        var result = new List<DateTime>();
        int ordinal;
        try { ordinal = reader.GetOrdinal("RevisionHistory"); }
        catch (IndexOutOfRangeException) { return result; }

        if (reader.IsDBNull(ordinal)) return result;

        var raw = reader.GetString(ordinal);
        foreach (var part in raw.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            if (DateTime.TryParse(part, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var dt))
            {
                result.Add(dt);
            }
        }
        return result;
    }
}
