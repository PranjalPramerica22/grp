using TaskTracker.Models.Entities;

namespace TaskTracker.Infrastructure;

public class EmailTemplateHelper
{
    public static string GetTaskCreatedHtml(EmailNotificationModel model)
    {
        string templatePath = GetTemplatePath("TaskCreated.html");
        string html = File.ReadAllText(templatePath);
        return Replace(html, model);
    }

    public static string GetTaskCompletedHtml(EmailNotificationModel model)
    {
        string templatePath = GetTemplatePath("TaskCompleted.html");
        string html = File.ReadAllText(templatePath);
        return Replace(html, model);
    }

    private static string GetTemplatePath(string fileName)
    {
        // Try multiple paths to handle both dev and IIS published scenarios
        var paths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Templates", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "Templates", fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", fileName)
        };

        foreach (var path in paths)
        {
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"Email template '{fileName}' not found. Searched: {string.Join(", ", paths)}");
    }

    private static string Replace(string html, EmailNotificationModel model)
    {
        html = html.Replace("{{AssigneeName}}", model.AssigneeName);
        html = html.Replace("{{CreatorName}}", model.CreatorName);
        html = html.Replace("{{ProjectName}}", model.ProjectName);
        html = html.Replace("{{TaskDescription}}", model.TaskDescription);
        html = html.Replace("{{Priority}}", model.Priority);
        html = html.Replace("{{PlannedStartDate}}", model.PlannedStartDate);
        html = html.Replace("{{PlannedEndDate}}", model.PlannedEndDate);
        html = html.Replace("{{CompletedDate}}", model.CompletedDate);
        html = html.Replace("{{Remarks}}", model.Remarks);
        html = html.Replace("{{LinkUrl}}", model.LinkUrl);
        return html;
    }
}
