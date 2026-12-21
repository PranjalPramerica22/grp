-- =============================================
-- Task Tracker Database - Stored Procedures
-- =============================================

USE [TaskTrackerDB]
GO

-- =============================================
-- usp_Get_EmployeeByLanId
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_EmployeeByLanId')
    DROP PROCEDURE usp_Get_EmployeeByLanId
GO

CREATE PROCEDURE usp_Get_EmployeeByLanId
    @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive, CreatedOn
    FROM EmployeeMaster
    WHERE LanID = @LanID AND IsActive = 1;
END
GO

-- =============================================
-- usp_Check_HasDirectReports
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Check_HasDirectReports')
    DROP PROCEDURE usp_Check_HasDirectReports
GO

CREATE PROCEDURE usp_Check_HasDirectReports
    @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM EmployeeMaster WHERE ManagerLanID = @LanID AND IsActive = 1)
        SELECT CAST(1 AS BIT) AS HasDR;
    ELSE
        SELECT CAST(0 AS BIT) AS HasDR;
END
GO

-- =============================================
-- usp_Get_DashboardCounts
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardCounts')
    DROP PROCEDURE usp_Get_DashboardCounts
GO

CREATE PROCEDURE usp_Get_DashboardCounts
    @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM TaskMaster WHERE CreatedByLanID = @LanID) AS CreatedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID) AS AssignedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 1) AS PendingCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 5) AS CompletedCount,
        (SELECT COUNT(*) FROM TaskDetails td
         INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
         WHERE td.UserLanID = @LanID AND td.Status NOT IN (4,5) AND tm.DeadLineDate < GETDATE()) AS OverdueCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 3) AS NeedsReviewCount;
END
GO

-- =============================================
-- usp_Get_DashboardTasksByFilter
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardTasksByFilter')
    DROP PROCEDURE usp_Get_DashboardTasksByFilter
GO

CREATE PROCEDURE usp_Get_DashboardTasksByFilter
    @LanID VARCHAR(50),
    @Filter VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE (
        (@Filter = 'all' AND td.UserLanID = @LanID) OR
        (@Filter = 'created' AND tm.CreatedByLanID = @LanID) OR
        (@Filter = 'assigned' AND td.UserLanID = @LanID) OR
        (@Filter = 'pending' AND td.UserLanID = @LanID AND td.Status = 1) OR
        (@Filter = 'completed' AND td.UserLanID = @LanID AND td.Status = 5) OR
        (@Filter = 'overdue' AND td.UserLanID = @LanID AND td.Status NOT IN (4,5) AND tm.DeadLineDate < GETDATE()) OR
        (@Filter = 'needsreview' AND td.UserLanID = @LanID AND td.Status = 3)
    )
    ORDER BY tm.DeadLineDate ASC;
END
GO

-- =============================================
-- usp_Create_Task
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Task')
    DROP PROCEDURE usp_Create_Task
GO

CREATE PROCEDURE usp_Create_Task
    @ProjectName VARCHAR(200),
    @Task VARCHAR(MAX),
    @CreatedBy VARCHAR(50),
    @Deadline DATETIME,
    @Priority VARCHAR(20),
    @Hours DECIMAL(5,2) = NULL,
    @TaskMasterID INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO TaskMaster (ProjectName, TaskToBeDone, CreatedByLanID, DeadLineDate, Priority, EstimatedHours, Status)
    VALUES (@ProjectName, @Task, @CreatedBy, @Deadline, @Priority, @Hours, 1);

    SET @TaskMasterID = SCOPE_IDENTITY();
END
GO

-- =============================================
-- usp_Create_Assignment
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Assignment')
    DROP PROCEDURE usp_Create_Assignment
GO

CREATE PROCEDURE usp_Create_Assignment
    @TaskMasterID INT,
    @UserLanID VARCHAR(50),
    @AssignedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO TaskDetails (TaskMasterID, UserLanID, Status)
    VALUES (@TaskMasterID, @UserLanID, 1);
END
GO

-- =============================================
-- usp_Get_AssignedTasks
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignedTasks')
    DROP PROCEDURE usp_Get_AssignedTasks
GO

CREATE PROCEDURE usp_Get_AssignedTasks
    @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.UserLanID = @UserLanID
    ORDER BY tm.DeadLineDate ASC;
END
GO

-- =============================================
-- usp_Get_AssignmentDetail
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetail')
    DROP PROCEDURE usp_Get_AssignmentDetail
GO

CREATE PROCEDURE usp_Get_AssignmentDetail
    @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID;
END
GO

-- =============================================
-- usp_Update_AssignmentStatus
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_AssignmentStatus')
    DROP PROCEDURE usp_Update_AssignmentStatus
GO

CREATE PROCEDURE usp_Update_AssignmentStatus
    @TaskDetailsID INT,
    @Status INT,
    @Remarks VARCHAR(MAX),
    @Document VARCHAR(500) = NULL,
    @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate ownership
    IF NOT EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID)
    BEGIN
        RAISERROR('Access denied: You can only update your own tasks.', 16, 1);
        RETURN;
    END

    -- Check if already completed
    IF EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND Status = 5)
    BEGIN
        RAISERROR('Task is already completed. No further updates allowed.', 16, 1);
        RETURN;
    END

    -- Update status
    UPDATE TaskDetails
    SET Status = @Status, UpdatedOn = GETDATE()
    WHERE TaskDetailsID = @TaskDetailsID;

    -- Insert trail
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @UserLanID, @Status, @Remarks, @Document);
END
GO

-- =============================================
-- usp_Get_TaskRemarks
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_TaskRemarks')
    DROP PROCEDURE usp_Get_TaskRemarks
GO

CREATE PROCEDURE usp_Get_TaskRemarks
    @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.TaskDetailsTrailId, t.TaskDetailsID, t.UserLanID,
           e.EmployeeName AS UserName, t.Status, s.StatusName,
           t.Remarks, t.Document, t.CreatedOn
    FROM TaskDetailsTrail t
    LEFT JOIN EmployeeMaster e ON t.UserLanID = e.LanID
    LEFT JOIN StatusMaster s ON t.Status = s.StatusId
    WHERE t.TaskDetailsID = @TaskDetailsID
    ORDER BY t.CreatedOn DESC;
END
GO

-- =============================================
-- usp_Get_CreatedTasks
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CreatedTasks')
    DROP PROCEDURE usp_Get_CreatedTasks
GO

CREATE PROCEDURE usp_Get_CreatedTasks
    @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Result set 1: Tasks
    SELECT tm.TaskMasterID, tm.ProjectName, tm.TaskToBeDone, tm.DeadLineDate,
           tm.Priority, tm.EstimatedHours, tm.Status, s.StatusName,
           tm.CreatedOn, tm.CompletedOn
    FROM TaskMaster tm
    INNER JOIN StatusMaster s ON tm.Status = s.StatusId
    WHERE tm.CreatedByLanID = @CreatorLanID
    ORDER BY tm.DeadLineDate ASC;

    -- Result set 2: Assignees for those tasks
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    WHERE tm.CreatedByLanID = @CreatorLanID;
END
GO

-- =============================================
-- usp_Complete_Task
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Complete_Task')
    DROP PROCEDURE usp_Complete_Task
GO

CREATE PROCEDURE usp_Complete_Task
    @TaskMasterID INT,
    @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate ownership
    IF NOT EXISTS (SELECT 1 FROM TaskMaster WHERE TaskMasterID = @TaskMasterID AND CreatedByLanID = @CreatorLanID)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- Check all assignees are completed
    IF EXISTS (SELECT 1 FROM TaskDetails WHERE TaskMasterID = @TaskMasterID AND Status != 5)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- Mark task as completed
    UPDATE TaskMaster
    SET Status = 5, CompletedOn = GETDATE(), UpdatedOn = GETDATE()
    WHERE TaskMasterID = @TaskMasterID;

    SELECT CAST(1 AS BIT) AS Result;
END
GO

-- =============================================
-- usp_Get_TeamMembers
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_TeamMembers')
    DROP PROCEDURE usp_Get_TeamMembers
GO

CREATE PROCEDURE usp_Get_TeamMembers
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT e.LanID, e.EmployeeName, e.Email, e.Designation, e.Department,
           ISNULL((SELECT COUNT(*) FROM TaskDetails td WHERE td.UserLanID = e.LanID), 0) AS TotalTasks,
           ISNULL((SELECT COUNT(*) FROM TaskDetails td WHERE td.UserLanID = e.LanID AND td.Status IN (1,2,3)), 0) AS PendingTasks,
           ISNULL((SELECT COUNT(*) FROM TaskDetails td WHERE td.UserLanID = e.LanID AND td.Status = 5), 0) AS CompletedTasks
    FROM EmployeeMaster e
    WHERE e.ManagerLanID = @ManagerLanID AND e.IsActive = 1
    ORDER BY e.EmployeeName;
END
GO

-- =============================================
-- usp_Get_MemberTasks
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MemberTasks')
    DROP PROCEDURE usp_Get_MemberTasks
GO

CREATE PROCEDURE usp_Get_MemberTasks
    @MemberLanID VARCHAR(50),
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate: member must report to this manager
    IF NOT EXISTS (SELECT 1 FROM EmployeeMaster WHERE LanID = @MemberLanID AND ManagerLanID = @ManagerLanID AND IsActive = 1)
    BEGIN
        RAISERROR('Access denied: This employee does not report to you.', 16, 1);
        RETURN;
    END

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.UserLanID = @MemberLanID
    ORDER BY tm.DeadLineDate ASC;
END
GO

-- =============================================
-- usp_Get_MemberTaskTimeline
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MemberTaskTimeline')
    DROP PROCEDURE usp_Get_MemberTaskTimeline
GO

CREATE PROCEDURE usp_Get_MemberTaskTimeline
    @TaskDetailsID INT,
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate: task's assignee must report to this manager
    IF NOT EXISTS (
        SELECT 1 FROM TaskDetails td
        INNER JOIN EmployeeMaster e ON td.UserLanID = e.LanID
        WHERE td.TaskDetailsID = @TaskDetailsID AND e.ManagerLanID = @ManagerLanID
    )
    BEGIN
        RAISERROR('Access denied: This task does not belong to your direct report.', 16, 1);
        RETURN;
    END

    SELECT t.TaskDetailsTrailId, t.TaskDetailsID, t.UserLanID,
           e.EmployeeName AS UserName, t.Status, s.StatusName,
           t.Remarks, t.Document, t.CreatedOn
    FROM TaskDetailsTrail t
    LEFT JOIN EmployeeMaster e ON t.UserLanID = e.LanID
    LEFT JOIN StatusMaster s ON t.Status = s.StatusId
    WHERE t.TaskDetailsID = @TaskDetailsID
    ORDER BY t.CreatedOn DESC;
END
GO

-- =============================================
-- usp_Get_EmployeesForAssignment
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_EmployeesForAssignment')
    DROP PROCEDURE usp_Get_EmployeesForAssignment
GO

CREATE PROCEDURE usp_Get_EmployeesForAssignment
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Return all active employees (can assign to anyone)
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, Department
    FROM EmployeeMaster
    WHERE IsActive = 1
    ORDER BY EmployeeName;
END
GO

PRINT 'All stored procedures created successfully.'
GO
