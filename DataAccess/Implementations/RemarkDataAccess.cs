using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Implementations;

public class RemarkDataAccess : IRemarkDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public RemarkDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<TaskRemark>> GetTaskRemarks(int taskDetailsId)
    {
        var remarks = new List<TaskRemark>();

        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Get_TaskRemarks", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });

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

    public async Task AddCreatorRemark(int taskDetailsId, string creatorLanId, string remarks, string? document)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("usp_Add_CreatorRemark", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add(new SqlParameter("@TaskDetailsID", SqlDbType.Int) { Value = taskDetailsId });
        command.Parameters.Add(new SqlParameter("@CreatorLanID", SqlDbType.VarChar, 50) { Value = creatorLanId });
        command.Parameters.Add(new SqlParameter("@Remarks", SqlDbType.VarChar, -1) { Value = remarks });
        command.Parameters.Add(new SqlParameter("@Document", SqlDbType.VarChar, 500) { Value = (object?)document ?? DBNull.Value });

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
