using System.Data;
using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess;
using TaskTracker.Infrastructure;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;
    private readonly SqlConnectionFactory _connectionFactory;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger, SqlConnectionFactory connectionFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _connectionFactory = connectionFactory;
    }

    public bool SendEmail(string to, string subject, string body, string cc = "", string bcc = "")
    {
        bool send = false;

        try
        {
            if (string.IsNullOrWhiteSpace(to))
                return false;

            string smtpHost = _configuration["MailServer"] ?? "10.60.196.11";
            int smtpPort = Convert.ToInt32(_configuration["MailServerPort"] ?? "25");
            string senderEmail = _configuration["SenderEmailId"] ?? "alerts@pramericalife.in";

            MailMessage mail = new MailMessage();
            mail.From = new MailAddress(senderEmail, "Pramerica Life");
            mail.To.Add(to);

            if (!string.IsNullOrWhiteSpace(cc))
                mail.CC.Add(cc);

            if (!string.IsNullOrWhiteSpace(bcc))
                mail.Bcc.Add(bcc);

            mail.Subject = subject;
            mail.SubjectEncoding = Encoding.UTF8;
            mail.BodyEncoding = Encoding.UTF8;
            mail.IsBodyHtml = true;
            mail.Body = body;

            SmtpClient smtp = new SmtpClient(smtpHost, smtpPort);
            smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
            smtp.UseDefaultCredentials = true;
            smtp.EnableSsl = false;

            smtp.Send(mail);
            send = true;

            _logger.LogInformation("Email sent to {To} | Subject: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            send = false;
            _logger.LogError(ex, "Email failed to {To} | Subject: {Subject}", to, subject);
            LogEmailErrorToDb(to, subject, ex);
        }

        return send;
    }

    public bool SendTaskCreated(string email, Models.Entities.EmailNotificationModel model)
    {
        string subject = "New Task Assigned - " + model.ProjectName;
        string body = EmailTemplateHelper.GetTaskCreatedHtml(model);
        return SendEmail(email, subject, body);
    }

    public bool SendTaskCompleted(string email, Models.Entities.EmailNotificationModel model)
    {
        string subject = "Task Completed - " + model.ProjectName;
        string body = EmailTemplateHelper.GetTaskCompletedHtml(model);
        return SendEmail(email, subject, body);
    }

    private void LogEmailErrorToDb(string to, string subject, Exception ex)
    {
        try
        {
            using var conn = _connectionFactory.CreateConnection();
            using var cmd = new SqlCommand("usp_Insert_ErrorLog", conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@UserLanID", DBNull.Value);
            cmd.Parameters.AddWithValue("@RequestPath", $"EMAIL → {to}");
            cmd.Parameters.AddWithValue("@QueryString", $"Subject: {subject}");
            cmd.Parameters.AddWithValue("@HttpMethod", "SMTP");
            cmd.Parameters.AddWithValue("@Controller", "EmailService");
            cmd.Parameters.AddWithValue("@Action", "SendEmail");
            cmd.Parameters.AddWithValue("@ExceptionType", ex.GetType().FullName ?? "");
            cmd.Parameters.AddWithValue("@ErrorMessage", ex.Message);
            cmd.Parameters.AddWithValue("@StackTrace", ex.StackTrace ?? "");
            cmd.Parameters.AddWithValue("@InnerException", ex.InnerException?.Message ?? "");
            cmd.Parameters.AddWithValue("@MachineName", Environment.MachineName);
            cmd.Parameters.AddWithValue("@IPAddress", DBNull.Value);
            conn.Open();
            cmd.ExecuteNonQuery();
        }
        catch { /* If DB log fails too, just swallow */ }
    }
}
