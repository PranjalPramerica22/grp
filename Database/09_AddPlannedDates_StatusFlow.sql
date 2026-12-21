-- =============================================
-- 09: Add PlannedStartDate, rename logic, allow Status=0 for remark-only
-- =============================================

-- Add PlannedStartDate column to TaskMaster
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('TaskMaster') AND name = 'PlannedStartDate')
BEGIN
    ALTER TABLE TaskMaster ADD PlannedStartDate DATETIME NULL;
    PRINT 'Added PlannedStartDate to TaskMaster.'
END
GO

-- Allow Status = 0 in TaskDetailsTrail (remark-only entries)
-- The FK to StatusMaster won't allow 0, so remove FK if exists or add Status 0
IF NOT EXISTS (SELECT 1 FROM StatusMaster WHERE StatusId = 0)
BEGIN
    INSERT INTO StatusMaster (StatusId, StatusName) VALUES (0, 'Remark');
    PRINT 'Added StatusId=0 (Remark) to StatusMaster.'
END
GO

-- Update usp_Create_Task to include PlannedStartDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Task')
    DROP PROCEDURE usp_Create_Task
GO
CREATE PROCEDURE usp_Create_Task
    @ProjectName VARCHAR(200),
    @Task VARCHAR(MAX),
    @CreatedBy VARCHAR(50),
    @PlannedStartDate DATETIME,
    @Deadline DATETIME,
    @Priority VARCHAR(20),
    @Hours DECIMAL(5,2) = NULL,
    @TaskMasterID INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO TaskMaster (ProjectName, TaskToBeDone, CreatedByLanID, PlannedStartDate, DeadLineDate, Priority, EstimatedHours, Status)
    VALUES (@ProjectName, @Task, @CreatedBy, @PlannedStartDate, @Deadline, @Priority, @Hours, 1);
    SET @TaskMasterID = SCOPE_IDENTITY();
END
GO

-- Update usp_Get_AssignedTasks to include PlannedStartDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignedTasks')
    DROP PROCEDURE usp_Get_AssignedTasks
GO
CREATE PROCEDURE usp_Get_AssignedTasks @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.UserLanID = @UserLanID
    ORDER BY tm.DeadLineDate ASC;
END
GO

-- Update usp_Get_AssignmentDetail
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetail')
    DROP PROCEDURE usp_Get_AssignmentDetail
GO
CREATE PROCEDURE usp_Get_AssignmentDetail @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID;
END
GO

-- Update usp_Get_AssignmentDetailForCreator
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetailForCreator')
    DROP PROCEDURE usp_Get_AssignmentDetailForCreator
GO
CREATE PROCEDURE usp_Get_AssignmentDetailForCreator @TaskDetailsID INT, @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID AND tm.CreatedByLanID = @CreatorLanID;
END
GO

-- New SP: usp_Add_CreatorRemark (creator adds remark only, no status change)
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Add_CreatorRemark')
    DROP PROCEDURE usp_Add_CreatorRemark
GO
CREATE PROCEDURE usp_Add_CreatorRemark
    @TaskDetailsID INT,
    @CreatorLanID VARCHAR(50),
    @Remarks VARCHAR(MAX),
    @Document VARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate: the parent task must be created by this user
    IF NOT EXISTS (
        SELECT 1 FROM TaskDetails td
        INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
        WHERE td.TaskDetailsID = @TaskDetailsID AND tm.CreatedByLanID = @CreatorLanID
    )
    BEGIN
        RAISERROR('Access denied: You are not the creator of this task.', 16, 1);
        RETURN;
    END

    -- Insert remark with Status=0 (remark only, no status change)
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @CreatorLanID, 0, @Remarks, @Document);
END
GO

-- Update usp_Get_TaskRemarks to show Status=0 as 'Remark'
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_TaskRemarks')
    DROP PROCEDURE usp_Get_TaskRemarks
GO
CREATE PROCEDURE usp_Get_TaskRemarks @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.TaskDetailsTrailId, t.TaskDetailsID, t.UserLanID,
           e.EmployeeName AS UserName, t.Status,
           CASE WHEN t.Status = 0 THEN 'Remark' ELSE s.StatusName END AS StatusName,
           t.Remarks, t.Document, t.CreatedOn
    FROM TaskDetailsTrail t
    LEFT JOIN EmployeeMaster e ON t.UserLanID = e.LanID
    LEFT JOIN StatusMaster s ON t.Status = s.StatusId
    WHERE t.TaskDetailsID = @TaskDetailsID
    ORDER BY t.CreatedOn DESC;
END
GO

-- Update usp_Get_DashboardTasksByFilter to include PlannedStartDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardTasksByFilter')
    DROP PROCEDURE usp_Get_DashboardTasksByFilter
GO
CREATE PROCEDURE usp_Get_DashboardTasksByFilter @LanID VARCHAR(50), @Filter VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn,
           tm.ProjectName, tm.TaskToBeDone, tm.CreatedByLanID,
           ce.EmployeeName AS CreatedByName,
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours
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

PRINT 'Script 09 completed successfully.'
GO
