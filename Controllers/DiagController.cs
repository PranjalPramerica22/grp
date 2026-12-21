using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using TaskTracker.Infrastructure;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Controllers;

[Route("Diag")]
[AllowAnonymous]
public class DiagController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly ADService _adService;
    private readonly IEmailService _emailService;

    public DiagController(IConfiguration configuration, ADService adService, IEmailService emailService)
    {
        _configuration = configuration;
        _adService = adService;
        _emailService = emailService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index()
    
    {
        var lines = new List<string>();
        lines.Add("=== TASK TRACKER DIAGNOSTICS ===");
        lines.Add($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add($"Machine: {Environment.MachineName}");
        lines.Add($"OS User: {Environment.UserName}");
        lines.Add("");

        // === AUTHENTICATION ===
        lines.Add("=== CURRENT AUTH STATUS ===");
        lines.Add($"IsAuthenticated: {User.Identity?.IsAuthenticated}");
        if (User.Identity?.IsAuthenticated == true)
        {
            lines.Add($"LanID (cookie): {User.FindFirstValue(ClaimTypes.NameIdentifier)}");
            lines.Add($"Name (cookie): {User.FindFirstValue(ClaimTypes.Name)}");
            lines.Add($"HasDR (cookie): {User.FindFirstValue("HasDR")}");
        }
        lines.Add("");

        // === DATABASE CONNECTION ===
        lines.Add("=== DATABASE CONNECTION ===");
        var connStr = _configuration.GetConnectionString("DefaultConnection") ?? "NOT SET";
        lines.Add($"ConnStr: {MaskPwd(connStr)}");
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            lines.Add($"Status: SUCCESS (DB: {conn.Database}, Server: {conn.ServerVersion})");

            // Employee count
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM EmployeeMaster", conn);
            lines.Add($"EmployeeMaster rows: {(int)cmd.ExecuteScalar()}");

            // Check P040611 in DB
            using var cmd2 = new SqlCommand("SELECT LanID, EmployeeName FROM EmployeeMaster WHERE LanID = 'P040611'", conn);
            using var rdr = cmd2.ExecuteReader();
            if (rdr.Read())
                lines.Add($"P040611 in DB: YES ({rdr.GetString(1)})");
            else
                lines.Add("P040611 in DB: NO!");
            rdr.Close();

            conn.Close();
        }
        catch (Exception ex)
        {
            lines.Add($"Status: FAILED - {ex.Message}");
        }
        lines.Add("");

        // === AD USER INFO (P034756) ===
        lines.Add("=== AD USER INFO: P034756 ===");
        try
        {
            var adUser = _adService.GetUserAndManagerDetails("P034756");
            if (adUser != null)
            {
                lines.Add($"  LanID: {adUser.LanID}");
                lines.Add($"  Name: {adUser.Name}");
                lines.Add($"  Email: {adUser.Email}");
                lines.Add($"  Designation: {adUser.Designation}");
                lines.Add($"  EmployeeID: {adUser.EmployeeID}");
                lines.Add($"  Department: {adUser.Department}");
                lines.Add($"  Company: {adUser.Company}");
                lines.Add($"  FromCache: {adUser.IsFromCache}");
                lines.Add($"  --- Manager ---");
                lines.Add($"  ManagerLanID: {adUser.ManagerLanID}");
                lines.Add($"  ManagerName: {adUser.ManagerName}");
                lines.Add($"  ManagerEmail: {adUser.ManagerEmail}");
                lines.Add($"  ManagerDesig: {adUser.ManagerDesignation}");
                lines.Add("");
                lines.Add($"  AD VALIDATION: User '{adUser.LanID}' found in AD = VALID");
            }
            else
            {
                lines.Add("  Result: NOT FOUND in AD = INVALID");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"  ERROR: {ex.Message}");
        }
        lines.Add("");

        // === DIRECT REPORTS (P034756) ===
        lines.Add("=== DIRECT REPORTS OF P034756 ===");
        try
        {
            var drList = _adService.GetDirectReports("P034756");
            lines.Add($"  Total DR Count: {drList.Count}");
            lines.Add($"  HasDR: {(drList.Count > 0 ? "TRUE" : "FALSE")}");
            lines.Add("");
            if (drList.Count > 0)
            {
                lines.Add("  --- LIST ---");
                foreach (var dr in drList)
                {
                    lines.Add($"  [{dr.LanID}] {dr.Name} | {dr.Designation} | {dr.Department} | {dr.Email}");
                }
            }
        }
        catch (Exception ex)
        {
            lines.Add($"  ERROR: {ex.Message}");
        }
        lines.Add("");

        // === AD USER INFO (P040611 - your ID) ===
        lines.Add("=== AD USER INFO: P040611 ===");
        try
        {
            var adUser2 = _adService.GetUserAndManagerDetails("P040611");
            if (adUser2 != null)
            {
                lines.Add($"  LanID: {adUser2.LanID}");
                lines.Add($"  Name: {adUser2.Name}");
                lines.Add($"  Email: {adUser2.Email}");
                lines.Add($"  Designation: {adUser2.Designation}");
                lines.Add($"  Department: {adUser2.Department}");
                lines.Add($"  AD VALIDATION: VALID");
            }
            else
            {
                lines.Add("  Result: NOT FOUND = INVALID");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"  ERROR: {ex.Message}");
        }
        lines.Add("");

        // === DR of P040611 ===
        lines.Add("=== DIRECT REPORTS OF P040611 ===");
        try
        {
            var drList2 = _adService.GetDirectReports("P040611");
            lines.Add($"  Total DR Count: {drList2.Count}");
            if (drList2.Count > 0)
            {
                foreach (var dr in drList2)
                {
                    lines.Add($"  [{dr.LanID}] {dr.Name} | {dr.Designation}");
                }
            }
        }
        catch (Exception ex)
        {
            lines.Add($"  ERROR: {ex.Message}");
        }

        lines.Add("");
        lines.Add("=== END ===");

        return Content(string.Join("\n", lines), "text/plain");
    }

    [HttpGet("TestEmail")]
    public IActionResult TestEmail()
    {
        var lines = new List<string>();
        lines.Add("=== EMAIL TEST ===");
        lines.Add($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add($"Machine: {Environment.MachineName}");
        lines.Add($"MailServer: {_configuration["MailServer"]}");
        lines.Add($"MailServerPort: {_configuration["MailServerPort"]}");
        lines.Add($"SenderEmailId: {_configuration["SenderEmailId"]}");
        lines.Add("");

        var testTo = "pranjal.sharma@pramericalife.in";
        lines.Add($"Sending test email to: {testTo}");

        try
        {
            var result = _emailService.SendEmail(testTo, "कर्तव्य - Test Email", "<h3>This is a test email from Task Tracker (कर्तव्य)</h3><p>If you received this, email is working.</p>");
            lines.Add($"Result: {(result ? "SUCCESS" : "FAILED (returned false)")}");
        }
        catch (Exception ex)
        {
            lines.Add($"EXCEPTION: {ex.Message}");
            if (ex.InnerException != null)
                lines.Add($"Inner: {ex.InnerException.Message}");
            lines.Add($"Stack: {ex.StackTrace}");
        }

        lines.Add("");
        lines.Add("=== END ===");
        return Content(string.Join("\n", lines), "text/plain");
    }

    [HttpGet("TriggerOverdue")]
    public async Task<IActionResult> TriggerOverdue()
    {
        var lines = new List<string>();
        lines.Add("=== OVERDUE EMAIL TRIGGER ===");
        lines.Add($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add("");

        try
        {
            using var scope = HttpContext.RequestServices.CreateScope();
            var connFactory = scope.ServiceProvider.GetRequiredService<TaskTracker.DataAccess.SqlConnectionFactory>();
            var emailSvc = scope.ServiceProvider.GetRequiredService<IEmailService>();

            using var conn = connFactory.CreateConnection();
            await conn.OpenAsync();

            // Get overdue tasks
            var overdueTasks = new List<(string Project, string Task, string Assignee, string Priority, DateTime Deadline, string Dept)>();
            using (var cmd = new SqlCommand(@"
                SELECT tm.ProjectName, tm.TaskToBeDone, e.EmployeeName, tm.Priority, tm.DeadLineDate, e.Department
                FROM TaskDetails td
                INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
                LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
                WHERE td.Status NOT IN (4,5) AND tm.DeadLineDate < CAST(GETDATE() AS DATE)
                ORDER BY e.Department, tm.DeadLineDate", conn))
            {
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    overdueTasks.Add((
                        reader.IsDBNull(0) ? "" : reader.GetString(0),
                        reader.IsDBNull(1) ? "" : reader.GetString(1),
                        reader.IsDBNull(2) ? "" : reader.GetString(2),
                        reader.IsDBNull(3) ? "" : reader.GetString(3),
                        reader.IsDBNull(4) ? DateTime.MinValue : reader.GetDateTime(4),
                        reader.IsDBNull(5) ? "" : reader.GetString(5)
                    ));
                }
            }

            lines.Add($"Overdue tasks found: {overdueTasks.Count}");
            lines.Add("");

            // Get VH/CTO recipients
            var leaders = new List<(string Email, string Name, string Dept, string Role)>();
            using (var cmd2 = new SqlCommand(@"
                SELECT Email, EmployeeName, Department, UserRole
                FROM EmployeeMaster
                WHERE UserRole IN ('VH','CTO') AND IsActive = 1 AND Email IS NOT NULL AND Email != ''", conn))
            {
                using var reader2 = await cmd2.ExecuteReaderAsync();
                while (await reader2.ReadAsync())
                {
                    leaders.Add((reader2.GetString(0), reader2.GetString(1), reader2.IsDBNull(2) ? "" : reader2.GetString(2), reader2.GetString(3)));
                }
            }

            lines.Add($"VH/CTO recipients found: {leaders.Count}");
            foreach (var l in leaders)
                lines.Add($"  [{l.Role}] {l.Name} | {l.Dept} | {l.Email}");
            lines.Add("");

            if (overdueTasks.Count == 0)
            {
                lines.Add("No overdue tasks. No email sent.");
            }
            else
            {
                // Build email body (same as scheduler)
                var rows = "";
                int i = 1;
                foreach (var t in overdueTasks)
                    rows += $"<tr><td>{i++}</td><td>{t.Project}</td><td>{t.Task}</td><td>{t.Assignee}</td><td>{t.Priority}</td><td style='color:red;'>{t.Deadline:dd-MMM-yyyy}</td><td>{t.Dept}</td></tr>";

                var body = $@"<div style='font-family:Segoe UI,sans-serif;'>
                    <h3 style='color:#0B3D91;'>कर्तव्य - Overdue Tasks Report</h3>
                    <p>Dear Test User,</p>
                    <p>The following <strong>{overdueTasks.Count}</strong> task(s) are overdue:</p>
                    <table style='border-collapse:collapse;width:100%;font-size:13px;'>
                        <thead><tr style='background:#f5f7fa;'>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>#</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Project</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Task</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Assignee</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Priority</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Deadline</th>
                            <th style='padding:8px;border:1px solid #e2e8f0;'>Department</th>
                        </tr></thead>
                        <tbody>{rows}</tbody>
                    </table>
                    <p style='margin-top:16px;color:#64748b;font-size:12px;'>This is an automated email from कर्तव्य Task Tracker.</p>
                </div>";

                // Send test email
                var subject = $"कर्तव्य - {overdueTasks.Count} Overdue Task(s) Report [TEST]";
                var result = emailSvc.SendEmail("pranjal.sharma@pramericalife.in", subject, body);

                lines.Add($"Email sent to: pranjal.sharma@pramericalife.in");
                lines.Add($"Result: {(result ? "SUCCESS" : "FAILED")}");
                lines.Add($"Subject: {subject}");
                lines.Add("");
                lines.Add("=== EMAIL BODY PREVIEW ===");
                lines.Add(body);
            }
        }
        catch (Exception ex)
        {
            lines.Add($"ERROR: {ex.Message}");
            if (ex.InnerException != null) lines.Add($"Inner: {ex.InnerException.Message}");
        }

        lines.Add("");
        lines.Add("=== END ===");
        return Content(string.Join("\n", lines), "text/plain");
    }

    private static string MaskPwd(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var parts = s.Split(';');
        for (int i = 0; i < parts.Length; i++)
            if (parts[i].TrimStart().StartsWith("Password", StringComparison.OrdinalIgnoreCase))
                parts[i] = "Password=****";
        return string.Join(";", parts);
    }
}
