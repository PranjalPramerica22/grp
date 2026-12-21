using TaskTracker.Models;

namespace TaskTracker.Services.Contracts;

public interface IEmailService
{
    bool SendEmail(string to, string subject, string body, string cc = "", string bcc = "");

    bool SendTaskCreated(string email, Models.Entities.EmailNotificationModel model);

    bool SendTaskCompleted(string email, Models.Entities.EmailNotificationModel model);
}
