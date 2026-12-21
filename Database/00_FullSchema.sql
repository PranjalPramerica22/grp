-- =============================================
-- TASK TRACKER - COMPLETE DATABASE SCHEMA
-- =============================================
-- Run this on a NEW/EMPTY database.
-- It creates ALL tables, seeds data, and 
-- creates ALL stored procedures.
--
-- DATABASE: TaskTrackerDB (or any name you choose)
-- Update connection string in appsettings.json accordingly.
-- =============================================

-- =============================================
-- TABLES (5 total)
-- =============================================

-- 1. EmployeeMaster
CREATE TABLE [dbo].[EmployeeMaster] (
    EmployeeId      INT IDENTITY(1,1) PRIMARY KEY,
    LanID           VARCHAR(50) NOT NULL UNIQUE,
    EmployeeName    VARCHAR(200) NOT NULL,
    Email           VARCHAR(200) NULL,
    Designation     VARCHAR(100) NULL,
    Department      VARCHAR(100) NULL,
    ManagerLanID    VARCHAR(50) NULL,
    IsActive        BIT DEFAULT 1,
    CreatedOn       DATETIME DEFAULT GETDATE()
);
GO

-- 2. StatusMaster
CREATE TABLE [dbo].[StatusMaster] (
    StatusId        INT PRIMARY KEY,
    StatusName      VARCHAR(50) NOT NULL
);
GO

-- 3. TaskMaster
CREATE TABLE [dbo].[TaskMaster] (
    TaskMasterID    INT IDENTITY(1,1) PRIMARY KEY,
    ProjectName     VARCHAR(200) NOT NULL,
    TaskToBeDone    VARCHAR(MAX) NOT NULL,
    CreatedByLanID  VARCHAR(50) NOT NULL,
    DeadLineDate    DATETIME NOT NULL,
    Priority        VARCHAR(20) NOT NULL,
    EstimatedHours  DECIMAL(5,2) NULL,
    Status          INT NOT NULL DEFAULT 1,
    CreatedOn       DATETIME DEFAULT GETDATE(),
    UpdatedOn       DATETIME NULL,
    CompletedOn     DATETIME NULL
);
GO

-- 4. TaskDetails (Assignments)
CREATE TABLE [dbo].[TaskDetails] (
    TaskDetailsID   INT IDENTITY(1,1) PRIMARY KEY,
    TaskMasterID    INT NOT NULL,
    UserLanID       VARCHAR(50) NOT NULL,
    Status          INT NOT NULL DEFAULT 1,
    AssignedOn      DATETIME DEFAULT GETDATE(),
    UpdatedOn       DATETIME NULL
);
GO

-- 5. TaskDetailsTrail (Remarks/History)
CREATE TABLE [dbo].[TaskDetailsTrail] (
    TaskDetailsTrailId  INT IDENTITY(1,1) PRIMARY KEY,
    TaskDetailsID       INT NOT NULL,
    UserLanID           VARCHAR(50) NOT NULL,
    Status              INT NOT NULL,
    Remarks             VARCHAR(MAX) NOT NULL,
    Document            VARCHAR(500) NULL,
    CreatedOn           DATETIME DEFAULT GETDATE()
);
GO

-- =============================================
-- SEED DATA - StatusMaster
-- =============================================

INSERT INTO StatusMaster (StatusId, StatusName) VALUES
(1, 'Pending'),
(2, 'In Progress'),
(3, 'Needs Review'),
(4, 'Cancelled'),
(5, 'Completed');
GO

-- =============================================
-- SAMPLE EMPLOYEE DATA (adjust to your environment)
-- At minimum, add YOUR LanID so you can login.
-- =============================================

INSERT INTO EmployeeMaster (LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive) VALUES
('P040611', 'Pranjal Manager', 'pranjal@company.com', 'Senior Manager', 'IT', NULL, 1),
('EMP001', 'Alice Developer', 'alice@company.com', 'Software Engineer', 'IT', 'P040611', 1),
('EMP002', 'Bob Analyst', 'bob@company.com', 'Business Analyst', 'IT', 'P040611', 1),
('EMP003', 'Carol Tester', 'carol@company.com', 'QA Engineer', 'IT', 'P040611', 1),
('EMP004', 'Dave Designer', 'dave@company.com', 'UI/UX Designer', 'IT', 'P040611', 1),
('EMP005', 'Eve Lead', 'eve@company.com', 'Tech Lead', 'Engineering', 'P040611', 1);
GO

-- =============================================
-- STORED PROCEDURES (16 total)
-- =============================================

-- =============================================
-- 1. usp_Get_EmployeeByLanId
--    Used by: Login (validate employee exists)
-- =============================================
CREATE PROCEDURE usp_Get_EmployeeByLanId
    @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, 
           Department, ManagerLanID, IsActive, CreatedOn
    FROM EmployeeMaster
    WHERE LanID = @LanID AND IsActive = 1;
END
GO

-- =============================================
-- 2. usp_Check_HasDirectReports
--    Used by: Login (determine if user has team)
-- =============================================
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
-- 3. usp_Get_DashboardCounts
--    Used by: Dashboard (card counts)
-- =============================================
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
         WHERE td.UserLanID = @LanID AND td.Status NOT IN (4,5) 
         AND tm.DeadLineDate < GETDATE()) AS OverdueCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 3) AS NeedsReviewCount;
END
GO

-- =============================================
-- 4. usp_Get_DashboardTasksByFilter
--    Used by: Dashboard (AJAX filtered table)
-- =============================================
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
-- 5. usp_Create_Task
--    Used by: Create Task page
-- =============================================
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
-- 6. usp_Create_Assignment
--    Used by: Create Task (assigns user to task)
-- =============================================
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
-- 7. usp_Get_AssignedTasks
--    Used by: My Tasks page (list all assigned to user)
-- =============================================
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
-- 8. usp_Get_AssignmentDetail
--    Used by: Task Details page (single assignment)
-- =============================================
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
-- 9. usp_Get_AssignmentDetailForCreator
--    Used by: Created Tasks -> Assignee Timeline (READ-ONLY)
--    Security: Only returns data if parent task was created by this user
-- =============================================
CREATE PROCEDURE usp_Get_AssignmentDetailForCreator
    @TaskDetailsID INT,
    @CreatorLanID VARCHAR(50)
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
    WHERE td.TaskDetailsID = @TaskDetailsID
      AND tm.CreatedByLanID = @CreatorLanID;
END
GO

-- =============================================
-- 10. usp_Update_AssignmentStatus
--     Used by: Task Details -> Update Status
--     Security: Only assigned user can update. Cannot update if completed.
-- =============================================
CREATE PROCEDURE usp_Update_AssignmentStatus
    @TaskDetailsID INT,
    @Status INT,
    @Remarks VARCHAR(MAX),
    @Document VARCHAR(500) = NULL,
    @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: Only the assigned user can update their own task
    IF NOT EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID)
    BEGIN
        RAISERROR('Access denied: You can only update your own tasks.', 16, 1);
        RETURN;
    END

    -- Cannot update if already completed
    IF EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND Status = 5)
    BEGIN
        RAISERROR('Task is already completed. No further updates allowed.', 16, 1);
        RETURN;
    END

    -- Update status
    UPDATE TaskDetails
    SET Status = @Status, UpdatedOn = GETDATE()
    WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID;

    -- Insert trail/remark
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @UserLanID, @Status, @Remarks, @Document);
END
GO

-- =============================================
-- 11. usp_Get_TaskRemarks
--     Used by: Task Details page (activity trail)
-- =============================================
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
-- 12. usp_Get_CreatedTasks
--     Used by: Created Tasks page (2 result sets)
--     Result 1: Tasks created by user
--     Result 2: All assignees for those tasks
-- =============================================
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

    -- Result set 2: All assignees for those tasks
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
-- 13. usp_Complete_Task
--     Used by: Created Tasks -> Final Complete button
--     Security: Only creator can complete. ALL assignees must have Status=5.
-- =============================================
CREATE PROCEDURE usp_Complete_Task
    @TaskMasterID INT,
    @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: Only creator can final-complete
    IF NOT EXISTS (SELECT 1 FROM TaskMaster WHERE TaskMasterID = @TaskMasterID AND CreatedByLanID = @CreatorLanID)
    BEGIN
        SELECT CAST(0 AS BIT) AS Result;
        RETURN;
    END

    -- BUSINESS RULE: ALL assignees must be completed (Status = 5)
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

    -- Mark as completed
    UPDATE TaskMaster
    SET Status = 5, CompletedOn = GETDATE(), UpdatedOn = GETDATE()
    WHERE TaskMasterID = @TaskMasterID;

    SELECT CAST(1 AS BIT) AS Result;
END
GO

-- =============================================
-- 14. usp_Get_TeamMembers
--     Used by: My Team page (list direct reports)
-- =============================================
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
-- 15. usp_Get_MemberTasks
--     Used by: Team -> View member tasks (READ-ONLY)
--     Security: Validates manager-report relationship
-- =============================================
CREATE PROCEDURE usp_Get_MemberTasks
    @MemberLanID VARCHAR(50),
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: member must report to this manager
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
-- 16. usp_Get_MemberTaskTimeline
--     Used by: Team -> Timeline (READ-ONLY)
--     Security: Validates manager owns this report
-- =============================================
CREATE PROCEDURE usp_Get_MemberTaskTimeline
    @TaskDetailsID INT,
    @ManagerLanID VARCHAR(50)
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

-- =============================================
-- 17. usp_Get_EmployeesForAssignment
--     Used by: Create Task (assignee dropdown)
-- =============================================
CREATE PROCEDURE usp_Get_EmployeesForAssignment
    @ManagerLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, Department
    FROM EmployeeMaster
    WHERE IsActive = 1
    ORDER BY EmployeeName;
END
GO

-- =============================================
-- SCHEMA COMPLETE
-- =============================================

PRINT ''
PRINT '======================================================'
PRINT 'TASK TRACKER DATABASE SCHEMA - SETUP COMPLETE'
PRINT '======================================================'
PRINT ''
PRINT 'TABLES CREATED:'
PRINT '  1. EmployeeMaster     - Employee directory'
PRINT '  2. StatusMaster       - Status lookup (5 values)'
PRINT '  3. TaskMaster         - Parent tasks'
PRINT '  4. TaskDetails        - Task assignments (who is assigned)'
PRINT '  5. TaskDetailsTrail   - Remarks/activity history'
PRINT ''
PRINT 'STORED PROCEDURES CREATED:'
PRINT '  1.  usp_Get_EmployeeByLanId'
PRINT '  2.  usp_Check_HasDirectReports'
PRINT '  3.  usp_Get_DashboardCounts'
PRINT '  4.  usp_Get_DashboardTasksByFilter'
PRINT '  5.  usp_Create_Task'
PRINT '  6.  usp_Create_Assignment'
PRINT '  7.  usp_Get_AssignedTasks'
PRINT '  8.  usp_Get_AssignmentDetail'
PRINT '  9.  usp_Get_AssignmentDetailForCreator'
PRINT '  10. usp_Update_AssignmentStatus'
PRINT '  11. usp_Get_TaskRemarks'
PRINT '  12. usp_Get_CreatedTasks'
PRINT '  13. usp_Complete_Task'
PRINT '  14. usp_Get_TeamMembers'
PRINT '  15. usp_Get_MemberTasks'
PRINT '  16. usp_Get_MemberTaskTimeline'
PRINT '  17. usp_Get_EmployeesForAssignment'
PRINT ''
PRINT 'STATUS VALUES:'
PRINT '  1 = Pending'
PRINT '  2 = In Progress'
PRINT '  3 = Needs Review'
PRINT '  4 = Cancelled'
PRINT '  5 = Completed'
PRINT ''
PRINT 'NEXT STEPS:'
PRINT '  1. Insert your employees into EmployeeMaster'
PRINT '  2. Update appsettings.json with this DB connection string'
PRINT '  3. Run the application'
PRINT '======================================================'
GO
