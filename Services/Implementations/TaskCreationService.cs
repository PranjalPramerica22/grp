using TaskTracker.DataAccess.Contracts;
using TaskTracker.Infrastructure;
using TaskTracker.Models.Entities;
using TaskTracker.Models.Requests;
using TaskTracker.Models.ViewModels;
using TaskTracker.Services.Contracts;

namespace TaskTracker.Services.Implementations;

public class TaskCreationService : ITaskCreationService
{
    private readonly ITaskDataAccess _taskDataAccess;
    private readonly IAssignmentDataAccess _assignmentDataAccess;
    private readonly IEmployeeDataAccess _employeeDataAccess;
    private readonly ADService _adService;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _IEmailService;
    private readonly IConfiguration _configuration;

    public TaskCreationService(
        ITaskDataAccess taskDataAccess,
        IAssignmentDataAccess assignmentDataAccess,
        IEmployeeDataAccess employeeDataAccess,
        ADService adService,
        INotificationService notificationService,
        IEmailService EmailService,
        IConfiguration configuration)
    {
        _taskDataAccess = taskDataAccess;
        _assignmentDataAccess = assignmentDataAccess;
        _employeeDataAccess = employeeDataAccess;
        _adService = adService;
        _notificationService = notificationService;
        _IEmailService = EmailService;
        _configuration = configuration;
    }

    public async Task<CreateTaskPageModel> GetCreateTaskPage(string currentUserLanId)
    {
        var employees = GetAssigneesForDropdown(currentUserLanId);

        // If AD returned nothing, fallback to DB
        if (employees.Count == 0)
        {
            var dbEmployees = await _employeeDataAccess.GetEmployeesForAssignment(currentUserLanId);
            return new CreateTaskPageModel { AvailableEmployees = dbEmployees };
        }

        return new CreateTaskPageModel { AvailableEmployees = employees };
    }

    public async Task<int> CreateNewTask(NewTaskRequest request, string createdByLanId)
    {
        var taskMasterId = await _taskDataAccess.CreateTask(
            request.ProjectName,
            request.TaskToBeDone,
            createdByLanId,
            request.PlannedStartDate,
            request.DeadLineDate,
            request.Priority,
            request.EstimatedHours);

        // Get creator name for notification
        var creator = await _employeeDataAccess.GetEmployeeByLanId(createdByLanId);
        var creatorName = creator?.EmployeeName ?? createdByLanId;
        var Email = creator?.Email  ?? "";
        foreach (var assigneeLanId in request.AssigneeLanIDs)
        {
            var taskDetailsId = await _assignmentDataAccess.CreateAssignment(taskMasterId, assigneeLanId, createdByLanId);

            // Notify assignee
            try
            {
                await _notificationService.NotifyTaskAssigned(
                    assigneeLanId,
                    createdByLanId,
                    creatorName,
                    request.ProjectName,
                    taskDetailsId);
            }
            catch { }

            try
            {
                var assignee = _adService.GetUserAndManagerDetails(assigneeLanId);
                if (assignee != null && !string.IsNullOrWhiteSpace(assignee.Email))
                {
                    var emailModel = new Models.Entities.EmailNotificationModel
                    {
                        AssigneeName = assignee.Name,
                        CreatorName = creatorName,
                        ProjectName = request.ProjectName,
                        TaskDescription = request.TaskToBeDone,
                        Priority = request.Priority,
                        PlannedStartDate = request.PlannedStartDate.ToString("dd MMM yyyy"),
                        PlannedEndDate = request.DeadLineDate.ToString("dd MMM yyyy"),
                        LinkUrl = $"{_configuration["AppBaseUrl"]}/AssignedTasks/ViewTask/{taskDetailsId}"
                    };

                    _IEmailService.SendTaskCreated(assignee.Email, emailModel);
                }
            }
            catch (Exception emailEx)
            {
                // Log to console so we can see in server logs
                Console.WriteLine($"EMAIL ERROR for {assigneeLanId}: {emailEx.Message}");
                if (emailEx.InnerException != null)
                    Console.WriteLine($"INNER: {emailEx.InnerException.Message}");
            }
        }
        #region[old code]
        //foreach (var assigneeLanId in request.AssigneeLanIDs)
        //{
        //    await _assignmentDataAccess.CreateAssignment(taskMasterId, assigneeLanId, createdByLanId);

        //    // Notify assignee
        //    try
        //    {
        //        await _notificationService.NotifyTaskAssigned(assigneeLanId, createdByLanId, creatorName, request.ProjectName, taskMasterId);
        //    }
        //    catch { /* Don't fail task creation if notification fails */ }

        //    try
        //    {

        //        await _IEmailService.SendTaskCreated(Email.ToString(),EmailNotificationModel);
        //    }
        //    catch { }
        //}
        #endregion
        return taskMasterId;
    }

    /// <summary>
    /// Assignee dropdown binding:
    /// 1. Try recursive tree DR list from AD (entire hierarchy)
    /// 2. If empty, try direct DR list from AD (level-1)
    /// 3. If still empty, return empty (caller falls back to DB)
    /// Only applies if the logged-in user has AD direct reports.
    /// </summary>
    private List<Employee> GetAssigneesForDropdown(string currentUserLanId)
    {
        try
        {
            // Step 1: Recursive tree (all levels) — comment this block to disable
            var treeList = _adService.GetAllReporteesRecursive(currentUserLanId);
            if (treeList.Count > 0)
            {
                return ConvertADToEmployeeList(currentUserLanId, treeList);
            }

            // Step 2: Direct reports only (level-1)
            var drList = _adService.GetDirectReports(currentUserLanId);
            if (drList.Count > 0)
            {
                return ConvertADToEmployeeList(currentUserLanId, drList);
            }
        }
        catch
        {
            // AD not reachable
        }

        // Step 3: Return empty — caller will fallback to DB
        return new List<Employee>();
    }

    private static List<Employee> ConvertADToEmployeeList(string currentUserLanId, List<ADUserInfo> adList)
    {
        var result = new List<Employee>();

        // Include the logged-in user themselves
        result.Add(new Employee
        {
            LanID = currentUserLanId,
            EmployeeName = "(Self)",
            Designation = "Self-assign"
        });

        foreach (var ad in adList)
        {
            result.Add(new Employee
            {
                LanID = ad.LanID,
                EmployeeName = ad.Name,
                Email = ad.Email,
                Designation = ad.Designation,
                Department = ad.Department
            });
        }

        return result;
    }
}
