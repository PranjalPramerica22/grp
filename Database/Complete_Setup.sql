-- =============================================
-- Task Tracker - Complete Database Setup Script
-- Database: [Intranet 2.0]
-- Execute this script to create all required objects
-- =============================================

-- =============================================
-- TABLES
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeeMaster]'))
BEGIN
    CREATE TABLE [dbo].[EmployeeMaster] (
        EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
        LanID VARCHAR(50) NOT NULL UNIQUE,
        EmployeeName VARCHAR(200) NOT NULL,
        Email VARCHAR(200),
        Designation VARCHAR(100),
        Department VARCHAR(100),
        ManagerLanID VARCHAR(50) NULL,
        IsActive BIT DEFAULT 1,
        CreatedOn DATETIME DEFAULT GETDATE()
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[StatusMaster]'))
BEGIN
    CREATE TABLE [dbo].[StatusMaster] (
        StatusId INT PRIMARY KEY,
        StatusName VARCHAR(50) NOT NULL
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskMaster]'))
BEGIN
    CREATE TABLE [dbo].[TaskMaster] (
        TaskMasterID INT IDENTITY(1,1) PRIMARY KEY,
        ProjectName VARCHAR(200) NOT NULL,
        TaskToBeDone VARCHAR(MAX) NOT NULL,
        CreatedByLanID VARCHAR(50) NOT NULL,
        DeadLineDate DATETIME NOT NULL,
        Priority VARCHAR(20) NOT NULL,
        EstimatedHours DECIMAL(5,2) NULL,
        Status INT NOT NULL DEFAULT 1,
        CreatedOn DATETIME DEFAULT GETDATE(),
        UpdatedOn DATETIME NULL,
        CompletedOn DATETIME NULL,
        CONSTRAINT FK_TaskMaster_CreatedBy FOREIGN KEY (CreatedByLanID) REFERENCES EmployeeMaster(LanID),
        CONSTRAINT FK_TaskMaster_Status FOREIGN KEY (Status) REFERENCES StatusMaster(StatusId)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetails]'))
BEGIN
    CREATE TABLE [dbo].[TaskDetails] (
        TaskDetailsID INT IDENTITY(1,1) PRIMARY KEY,
        TaskMasterID INT NOT NULL,
        UserLanID VARCHAR(50) NOT NULL,
        Status INT NOT NULL DEFAULT 1,
        AssignedOn DATETIME DEFAULT GETDATE(),
        UpdatedOn DATETIME NULL,
        CONSTRAINT FK_TaskDetails_Task FOREIGN KEY (TaskMasterID) REFERENCES TaskMaster(TaskMasterID),
        CONSTRAINT FK_TaskDetails_User FOREIGN KEY (UserLanID) REFERENCES EmployeeMaster(LanID),
        CONSTRAINT FK_TaskDetails_Status FOREIGN KEY (Status) REFERENCES StatusMaster(StatusId)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetailsTrail]'))
BEGIN
    CREATE TABLE [dbo].[TaskDetailsTrail] (
        TaskDetailsTrailId INT IDENTITY(1,1) PRIMARY KEY,
        TaskDetailsID INT NOT NULL,
        UserLanID VARCHAR(50) NOT NULL,
        Status INT NOT NULL,
        Remarks VARCHAR(MAX) NOT NULL,
        Document VARCHAR(500) NULL,
        CreatedOn DATETIME DEFAULT GETDATE(),
        CONSTRAINT FK_Trail_TaskDetails FOREIGN KEY (TaskDetailsID) REFERENCES TaskDetails(TaskDetailsID),
        CONSTRAINT FK_Trail_Status FOREIGN KEY (Status) REFERENCES StatusMaster(StatusId)
    );
END
GO

-- =============================================
-- SEED STATUS MASTER
-- =============================================
IF NOT EXISTS (SELECT 1 FROM StatusMaster WHERE StatusId = 1)
BEGIN
    INSERT INTO StatusMaster (StatusId, StatusName) VALUES
    (1, 'Pending'),
    (2, 'In Progress'),
    (3, 'Needs Review'),
    (4, 'Cancelled'),
    (5, 'Completed');
END
GO

-- =============================================
-- INDEXES
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TaskDetails_UserLanID')
    CREATE NONCLUSTERED INDEX IX_TaskDetails_UserLanID ON TaskDetails(UserLanID);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TaskDetails_TaskMasterID')
    CREATE NONCLUSTERED INDEX IX_TaskDetails_TaskMasterID ON TaskDetails(TaskMasterID);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TaskMaster_CreatedByLanID')
    CREATE NONCLUSTERED INDEX IX_TaskMaster_CreatedByLanID ON TaskMaster(CreatedByLanID);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_EmployeeMaster_ManagerLanID')
    CREATE NONCLUSTERED INDEX IX_EmployeeMaster_ManagerLanID ON EmployeeMaster(ManagerLanID);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_TaskDetailsTrail_TaskDetailsID')
    CREATE NONCLUSTERED INDEX IX_TaskDetailsTrail_TaskDetailsID ON TaskDetailsTrail(TaskDetailsID);
GO

-- =============================================
-- STORED PROCEDURES
-- =============================================

-- usp_Get_EmployeeByLanId
IF OBJECT_ID('usp_Get_EmployeeByLanId', 'P') IS NOT NULL DROP PROCEDURE usp_Get_EmployeeByLanId;
GO
CREATE PROCEDURE usp_Get_EmployeeByLanId @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive, CreatedOn
    FROM EmployeeMaster WHERE LanID = @LanID AND IsActive = 1;
END
GO

-- usp_Check_HasDirectReports
IF OBJECT_ID('usp_Check_HasDirectReports', 'P') IS NOT NULL DROP PROCEDURE usp_Check_HasDirectReports;
GO
CREATE PROCEDURE usp_Check_HasDirectReports @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM EmployeeMaster WHERE ManagerLanID = @LanID AND IsActive = 1)
        SELECT CAST(1 AS BIT) AS HasDR;
    ELSE
        SELECT CAST(0 AS BIT) AS HasDR;
END
GO

-- usp_Get_DashboardCounts
IF OBJECT_ID('usp_Get_DashboardCounts', 'P') IS NOT NULL DROP PROCEDURE usp_Get_DashboardCounts;
GO
CREATE PROCEDURE usp_Get_DashboardCounts @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM TaskMaster WHERE CreatedByLanID = @LanID) AS CreatedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID) AS AssignedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 1) AS PendingCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 5) AS CompletedCount,
        (SELECT COUNT(*) FROM TaskDetails td INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
         WHERE td.UserLanID = @LanID AND td.Status NOT IN (4,5) AND tm.DeadLineDate < GETDATE()) AS OverdueCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 3) AS NeedsReviewCount;
END
GO

-- usp_Get_DashboardTasksByFilter
IF OBJECT_ID('usp_Get_DashboardTasksByFilter', 'P') IS NOT NULL DROP PROCEDURE usp_Get_DashboardTasksByFilter;
GO
CREATE PROCEDURE usp_Get_DashboardTasksByFilter @LanID VARCHAR(50), @Filter VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID, e.EmployeeName AS UserName,
           td.Status, s.StatusName, td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID, ce.EmployeeName AS CreatedByName,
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

-- usp_Create_Task
IF OBJECT_ID('usp_Create_Task', 'P') IS NOT NULL DROP PROCEDURE usp_Create_Task;
GO
CREATE PROCEDURE usp_Create_Task
    @ProjectName VARCHAR(200), @Task VARCHAR(MAX), @CreatedBy VARCHAR(50),
    @Deadline DATETIME, @Priority VARCHAR(20), @Hours DECIMAL(5,2) = NULL,
    @TaskMasterID INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO TaskMaster (ProjectName, TaskToBeDone, CreatedByLanID, DeadLineDate, Priority, EstimatedHours, Status)
    VALUES (@ProjectName, @Task, @CreatedBy, @Deadline, @Priority, @Hours, 1);
    SET @TaskMasterID = SCOPE_IDENTITY();
END
GO

-- usp_Create_Assignment
IF OBJECT_ID('usp_Create_Assignment', 'P') IS NOT NULL DROP PROCEDURE usp_Create_Assignment;
GO
CREATE PROCEDURE usp_Create_Assignment @TaskMasterID INT, @UserLanID VARCHAR(50), @AssignedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO TaskDetails (TaskMasterID, UserLanID, Status) VALUES (@TaskMasterID, @UserLanID, 1);
END
GO

-- usp_Get_AssignedTasks
IF OBJECT_ID('usp_Get_AssignedTasks', 'P') IS NOT NULL DROP PROCEDURE usp_Get_AssignedTasks;
GO
CREATE PROCEDURE usp_Get_AssignedTasks @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID, e.EmployeeName AS UserName,
           td.Status, s.StatusName, td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID, ce.EmployeeName AS CreatedByName,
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

-- usp_Get_AssignmentDetail (returns task details for any viewer - security at app layer)
IF OBJECT_ID('usp_Get_AssignmentDetail', 'P') IS NOT NULL DROP PROCEDURE usp_Get_AssignmentDetail;
GO
CREATE PROCEDURE usp_Get_AssignmentDetail @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID, e.EmployeeName AS UserName,
           td.Status, s.StatusName, td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID, ce.EmployeeName AS CreatedByName,
           tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID;
END
GO

-- usp_Update_AssignmentStatus (validates ownership in SQL)
IF OBJECT_ID('usp_Update_AssignmentStatus', 'P') IS NOT NULL DROP PROCEDURE usp_Update_AssignmentStatus;
GO
CREATE PROCEDURE usp_Update_AssignmentStatus
    @TaskDetailsID INT, @Status INT, @Remarks VARCHAR(MAX),
    @Document VARCHAR(500) = NULL, @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: Only the assigned user can update
    IF NOT EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID)
    BEGIN
        RAISERROR('Access denied: Only the assigned user can update this task.', 16, 1);
        RETURN;
    END

    -- Cannot update if already completed
    IF EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND Status = 5)
    BEGIN
        RAISERROR('Task is already completed. No further updates allowed.', 16, 1);
        RETURN;
    END

    -- Update status
    UPDATE TaskDetails SET Status = @Status, UpdatedOn = GETDATE()
    WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID;

    -- Insert trail
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @UserLanID, @Status, @Remarks, @Document);
END
GO

-- usp_Get_TaskRemarks
IF OBJECT_ID('usp_Get_TaskRemarks', 'P') IS NOT NULL DROP PROCEDURE usp_Get_TaskRemarks;
GO
CREATE PROCEDURE usp_Get_TaskRemarks @TaskDetailsID INT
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

-- usp_Get_CreatedTasks (2 result sets: tasks + assignees)
IF OBJECT_ID('usp_Get_CreatedTasks', 'P') IS NOT NULL DROP PROCEDURE usp_Get_CreatedTasks;
GO
CREATE PROCEDURE usp_Get_CreatedTasks @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- Result 1: Tasks created by this user
    SELECT tm.TaskMasterID, tm.ProjectName, tm.TaskToBeDone, tm.DeadLineDate,
           tm.Priority, tm.EstimatedHours, tm.Status, s.StatusName,
           tm.CreatedOn, tm.CompletedOn
    FROM TaskMaster tm
    INNER JOIN StatusMaster s ON tm.Status = s.StatusId
    WHERE tm.CreatedByLanID = @CreatorLanID
    ORDER BY tm.DeadLineDate ASC;

    -- Result 2: Assignees for those tasks
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    WHERE tm.CreatedByLanID = @CreatorLanID;
END
GO

-- usp_Complete_Task (validates ALL assignees completed + creator ownership)
IF OBJECT_ID('usp_Complete_Task', 'P') IS NOT NULL DROP PROCEDURE usp_Complete_Task;
GO
CREATE PROCEDURE usp_Complete_Task @TaskMasterID INT, @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: Only creator can mark final complete
    IF NOT EXISTS (SELECT 1 FROM TaskMaster WHERE TaskMasterID = @TaskMasterID AND CreatedByLanID = @CreatorLanID)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- Validate ALL assignees have Status = 5 (Completed)
    IF EXISTS (SELECT 1 FROM TaskDetails WHERE TaskMasterID = @TaskMasterID AND Status != 5)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- Must have at least one assignee
    IF NOT EXISTS (SELECT 1 FROM TaskDetails WHERE TaskMasterID = @TaskMasterID)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- Mark task as completed
    UPDATE TaskMaster SET Status = 5, CompletedOn = GETDATE(), UpdatedOn = GETDATE()
    WHERE TaskMasterID = @TaskMasterID;

    SELECT CAST(1 AS BIT) AS Result;
END
GO

-- usp_Get_TeamMembers
IF OBJECT_ID('usp_Get_TeamMembers', 'P') IS NOT NULL DROP PROCEDURE usp_Get_TeamMembers;
GO
CREATE PROCEDURE usp_Get_TeamMembers @ManagerLanID VARCHAR(50)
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

-- usp_Get_MemberTasks (validates manager-reportee relationship)
IF OBJECT_ID('usp_Get_MemberTasks', 'P') IS NOT NULL DROP PROCEDURE usp_Get_MemberTasks;
GO
CREATE PROCEDURE usp_Get_MemberTasks @MemberLanID VARCHAR(50), @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: member must report to this manager
    IF NOT EXISTS (SELECT 1 FROM EmployeeMaster WHERE LanID = @MemberLanID AND ManagerLanID = @ManagerLanID AND IsActive = 1)
    BEGIN
        RAISERROR('Access denied: This employee does not report to you.', 16, 1);
        RETURN;
    END

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID, e.EmployeeName AS UserName,
           td.Status, s.StatusName, td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID, ce.EmployeeName AS CreatedByName,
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

-- usp_Get_MemberTaskTimeline (validates manager-reportee)
IF OBJECT_ID('usp_Get_MemberTaskTimeline', 'P') IS NOT NULL DROP PROCEDURE usp_Get_MemberTaskTimeline;
GO
CREATE PROCEDURE usp_Get_MemberTaskTimeline @TaskDetailsID INT, @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: task's assignee must report to this manager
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

-- usp_Get_EmployeesForAssignment
IF OBJECT_ID('usp_Get_EmployeesForAssignment', 'P') IS NOT NULL DROP PROCEDURE usp_Get_EmployeesForAssignment;
GO
CREATE PROCEDURE usp_Get_EmployeesForAssignment @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, Department
    FROM EmployeeMaster WHERE IsActive = 1
    ORDER BY EmployeeName;
END
GO

-- =============================================
-- SAMPLE EMPLOYEE DATA (adjust to your environment)
-- =============================================
IF NOT EXISTS (SELECT 1 FROM EmployeeMaster WHERE LanID = 'P040611')
BEGIN
    INSERT INTO EmployeeMaster (LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive) VALUES
    ('P040611', 'Admin User', 'admin@company.com', 'Senior Manager', 'IT', NULL, 1);
END
GO

PRINT '=== Task Tracker database setup complete ==='
GO
