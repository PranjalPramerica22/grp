using Microsoft.AspNetCore.Authentication.Cookies;
using TaskTracker.DataAccess;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.DataAccess.Implementations;
using TaskTracker.Infrastructure;
using TaskTracker.Services.Contracts;
using TaskTracker.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

// Authentication - Cookie based
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.LogoutPath = "/Login/Logout";
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

//builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<TaskTracker.Infrastructure.NotificationCountFilter>();
});

// Infrastructure
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddScoped<ActiveDirectoryAuthenticator>();
builder.Services.AddScoped<ADService>();
builder.Services.AddScoped<SessionUserAccessor>();
builder.Services.AddScoped<CookieAuthManager>();

// Data Access
builder.Services.AddScoped<IEmployeeDataAccess, EmployeeDataAccess>();
builder.Services.AddScoped<ITaskDataAccess, TaskDataAccess>();
builder.Services.AddScoped<IAssignmentDataAccess, AssignmentDataAccess>();
builder.Services.AddScoped<IDashboardDataAccess, DashboardDataAccess>();
builder.Services.AddScoped<ITeamDataAccess, TeamDataAccess>();
builder.Services.AddScoped<IRemarkDataAccess, RemarkDataAccess>();
builder.Services.AddScoped<INotificationDataAccess, NotificationDataAccess>();
builder.Services.AddScoped<ICostSavingDataAccess, CostSavingDataAccess>();

// Services
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ITaskCreationService, TaskCreationService>();
builder.Services.AddScoped<IAssignedTaskService, AssignedTaskService>();
builder.Services.AddScoped<ICreatedTaskService, CreatedTaskService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// Background scheduler for overdue emails
builder.Services.AddHostedService<OverdueEmailScheduler>();

var app = builder.Build();

// Global error handling — logs to DB + console, shows friendly error page
app.UseMiddleware<TaskTracker.Middleware.GlobalExceptionHandler>();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.Run();
