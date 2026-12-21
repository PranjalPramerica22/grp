using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Infrastructure;

/// <summary>
/// Background service that sends overdue task emails to VH and CTO.
/// Runs daily at 9:00 AM.
/// </summary>
public class OverdueEmailScheduler : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueEmailScheduler> _logger;

    public OverdueEmailScheduler(IServiceProvider serviceProvider, ILogger<OverdueEmailScheduler> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var next9AM = now.Date.AddHours(9);

            // If 9 AM has passed today and we haven't sent yet, send now (app just started after 9 AM)
            if (now.Hour >= 9 && now.Hour < 10)
            {
                // We're in the 9 AM window — send immediately
                _logger.LogInformation("Overdue scheduler: running now (9 AM window)");
                try { await SendOverdueEmails(); } catch (Exception ex) { _logger.LogError(ex, "Scheduler failed"); }
                // Wait until tomorrow 9 AM
                next9AM = next9AM.AddDays(1);
            }
            else if (now.Hour >= 10)
            {
                // Past 9 AM today — schedule for tomorrow
                next9AM = next9AM.AddDays(1);
            }
            // else: before 9 AM today — wait for today's 9 AM

            var delay = next9AM - DateTime.Now;
            _logger.LogInformation("Overdue scheduler: next run at {NextRun} (in {Delay})", next9AM, delay);

            await Task.Delay(delay, stoppingToken);

            if (!stoppingToken.IsCancellationRequested)
            {
                try { await SendOverdueEmails(); } catch (Exception ex) { _logger.LogError(ex, "Scheduler failed"); }
            }
        }
    }

    public async Task SendOverdueEmails()
    {
        using var scope = _serviceProvider.CreateScope();
        var connFactory = scope.ServiceProvider.GetRequiredService<SqlConnectionFactory>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        using var conn = connFactory.CreateConnection();
        await conn.OpenAsync();

        // Get overdue tasks grouped by department
        var overdueTasks = new List<OverdueTaskInfo>();
        using (var cmd = new SqlCommand(@"
            SELECT td.TaskDetailsID, tm.ProjectName, tm.TaskToBeDone, tm.DeadLineDate, tm.Priority,
                   e.EmployeeName AS AssigneeName, e.Department
            FROM TaskDetails td
            INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
            LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
            WHERE td.Status NOT IN (4, 5)
              AND tm.DeadLineDate < CAST(GETDATE() AS DATE)
            ORDER BY e.Department, tm.DeadLineDate", conn))
        {
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                overdueTasks.Add(new OverdueTaskInfo
                {
                    ProjectName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    TaskDescription = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    DeadLineDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                    Priority = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    AssigneeName = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Department = reader.IsDBNull(6) ? "" : reader.GetString(6)
                });
            }
        }

        if (overdueTasks.Count == 0)
        {
            _logger.LogInformation("No overdue tasks found.");
            return;
        }

        // Get VH and CTO users
        var leaders = new List<(string Email, string Name, string Department, string Role)>();
        using (var cmd2 = new SqlCommand(@"
            SELECT Email, EmployeeName, Department, UserRole
            FROM EmployeeMaster
            WHERE UserRole IN ('VH', 'CTO') AND IsActive = 1 AND Email IS NOT NULL AND Email != ''", conn))
        {
            using var reader2 = await cmd2.ExecuteReaderAsync();
            while (await reader2.ReadAsync())
            {
                leaders.Add((
                    reader2.GetString(0),
                    reader2.GetString(1),
                    reader2.IsDBNull(2) ? "" : reader2.GetString(2),
                    reader2.GetString(3)
                ));
            }
        }

        // Send email to each VH/CTO with their department's overdue tasks
        foreach (var leader in leaders)
        {
            var deptTasks = overdueTasks;
            // CTO gets all tasks; VH gets only their department
            if (leader.Role == "VH")
                deptTasks = overdueTasks.Where(t => t.Department.Equals(leader.Department, StringComparison.OrdinalIgnoreCase)).ToList();

            if (deptTasks.Count == 0) continue;

            var body = BuildOverdueEmailBody(leader.Name, leader.Role, deptTasks);
            var subject = $"कर्तव्य - {deptTasks.Count} Overdue Task(s) Report";

            // FOR TESTING: send all to pranjal.sharma@pramericalife.in
            emailService.SendEmail("pranjal.sharma@pramericalife.in", subject, body);
            // PRODUCTION: uncomment below and remove line above
            // emailService.SendEmail(leader.Email, subject, body);

            _logger.LogInformation("Overdue email sent to {Name} ({Role}) - {Count} tasks", leader.Name, leader.Role, deptTasks.Count);
        }
    }

    private static string BuildOverdueEmailBody(string leaderName, string role, List<OverdueTaskInfo> tasks)
    {
        var rows = "";
        int i = 1;
        foreach (var t in tasks)
        {
            rows += $"<tr><td>{i++}</td><td>{t.ProjectName}</td><td>{t.TaskDescription}</td><td>{t.AssigneeName}</td><td>{t.Priority}</td><td style='color:red;'>{t.DeadLineDate:dd-MMM-yyyy}</td><td>{t.Department}</td></tr>";
        }

        return $@"
        <div style='font-family:Segoe UI,sans-serif;'>
            <h3 style='color:#0B3D91;'>कर्तव्य - Overdue Tasks Report</h3>
            <p>Dear {leaderName} ({role}),</p>
            <p>The following <strong>{tasks.Count}</strong> task(s) are overdue and need attention:</p>
            <table style='border-collapse:collapse;width:100%;font-size:13px;'>
                <thead>
                    <tr style='background:#f5f7fa;'>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>#</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Project</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Task</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Assignee</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Priority</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Deadline</th>
                        <th style='padding:8px;border:1px solid #e2e8f0;'>Department</th>
                    </tr>
                </thead>
                <tbody>{rows}</tbody>
            </table>
            <p style='margin-top:16px;color:#64748b;font-size:12px;'>This is an automated email from कर्तव्य Task Tracker.</p>
        </div>";
    }

    private class OverdueTaskInfo
    {
        public string ProjectName { get; set; } = "";
        public string TaskDescription { get; set; } = "";
        public DateTime DeadLineDate { get; set; }
        public string Priority { get; set; } = "";
        public string AssigneeName { get; set; } = "";
        public string Department { get; set; } = "";
    }
}
