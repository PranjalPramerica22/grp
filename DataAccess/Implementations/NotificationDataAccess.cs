using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Implementations;

public class NotificationDataAccess : INotificationDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public NotificationDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Notification>> GetNotifications(string lanId)
    {
        var list = new List<Notification>();
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Get_Notifications", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Notification
            {
                NotificationId = reader.GetInt32(reader.GetOrdinal("NotificationId")),
                ToLanID = reader.GetString(reader.GetOrdinal("ToLanID")),
                FromLanID = reader.GetString(reader.GetOrdinal("FromLanID")),
                FromName = reader.IsDBNull(reader.GetOrdinal("FromName")) ? null : reader.GetString(reader.GetOrdinal("FromName")),
                Message = reader.GetString(reader.GetOrdinal("Message")),
                LinkUrl = reader.IsDBNull(reader.GetOrdinal("LinkUrl")) ? null : reader.GetString(reader.GetOrdinal("LinkUrl")),
                IsRead = reader.GetBoolean(reader.GetOrdinal("IsRead")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            });
        }
        return list;
    }

    public async Task<int> GetUnreadCount(string lanId)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Get_NotificationCount", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await conn.OpenAsync();
        var result = await cmd.ExecuteScalarAsync();
        return result != null ? (int)result : 0;
    }

    public async Task MarkAsRead(int notificationId, string lanId)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_MarkNotificationRead", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(new SqlParameter("@NotificationId", SqlDbType.Int) { Value = notificationId });
        cmd.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task MarkAllAsRead(string lanId)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_MarkAllNotificationsRead", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(new SqlParameter("@LanID", SqlDbType.VarChar, 50) { Value = lanId });

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task InsertNotification(string toLanId, string fromLanId, string message, string? linkUrl)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Insert_Notification", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.Add(new SqlParameter("@ToLanID", SqlDbType.VarChar, 50) { Value = toLanId });
        cmd.Parameters.Add(new SqlParameter("@FromLanID", SqlDbType.VarChar, 50) { Value = fromLanId });
        cmd.Parameters.Add(new SqlParameter("@Message", SqlDbType.VarChar, 500) { Value = message });
        cmd.Parameters.Add(new SqlParameter("@LinkUrl", SqlDbType.VarChar, 300) { Value = (object?)linkUrl ?? DBNull.Value });

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }
}
