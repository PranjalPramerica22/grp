using System.Data;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess;

namespace TaskTracker.Middleware;

public class GlobalExceptionHandler
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly SqlConnectionFactory _connectionFactory;

    public GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger, SqlConnectionFactory connectionFactory)
    {
        _next = next;
        _logger = logger;
        _connectionFactory = connectionFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Log to console
            _logger.LogError(ex, "Unhandled exception at {Path}", context.Request.Path);

            // Log to DB
            await LogErrorToDatabase(context, ex);

            // Show friendly error page
            if (!context.Response.HasStarted)
            {
                context.Response.Clear();
                context.Response.StatusCode = 500;
                context.Response.Redirect("/Home/Error");
            }
        }
    }

    private async Task LogErrorToDatabase(HttpContext context, Exception ex)
    {
        try
        {
            var userLanId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var requestPath = context.Request.Path.ToString();
            var queryString = context.Request.QueryString.ToString();
            var httpMethod = context.Request.Method;
            var routeData = context.GetRouteData();
            var controller = routeData?.Values["controller"]?.ToString() ?? "";
            var action = routeData?.Values["action"]?.ToString() ?? "";
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "";

            using var connection = _connectionFactory.CreateConnection();
            using var command = new SqlCommand("usp_Insert_ErrorLog", connection);
            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.Add(new SqlParameter("@UserLanID", SqlDbType.VarChar, 50) { Value = (object?)userLanId ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@RequestPath", SqlDbType.VarChar, 500) { Value = (object?)requestPath ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@QueryString", SqlDbType.VarChar, 1000) { Value = (object?)queryString ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@HttpMethod", SqlDbType.VarChar, 10) { Value = (object?)httpMethod ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Controller", SqlDbType.VarChar, 100) { Value = (object?)controller ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Action", SqlDbType.VarChar, 100) { Value = (object?)action ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@ExceptionType", SqlDbType.VarChar, 200) { Value = ex.GetType().FullName ?? "" });
            command.Parameters.Add(new SqlParameter("@ErrorMessage", SqlDbType.VarChar, -1) { Value = ex.Message ?? "" });
            command.Parameters.Add(new SqlParameter("@StackTrace", SqlDbType.VarChar, -1) { Value = (object?)ex.StackTrace ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@InnerException", SqlDbType.VarChar, -1) { Value = (object?)ex.InnerException?.Message ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@MachineName", SqlDbType.VarChar, 100) { Value = Environment.MachineName });
            command.Parameters.Add(new SqlParameter("@IPAddress", SqlDbType.VarChar, 50) { Value = (object?)ipAddress ?? DBNull.Value });

            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception logEx)
        {
            // If DB logging fails, at least log to console
            _logger.LogError(logEx, "Failed to log error to database");
        }
    }
}
