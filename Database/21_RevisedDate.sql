-- =============================================
-- 21: Revised Date feature
-- =============================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('TaskDetails') AND name = 'RevisedDate')
BEGIN
    ALTER TABLE TaskDetails ADD RevisedDate DATETIME NULL;
    PRINT 'Added RevisedDate to TaskDetails.'
END
GO

-- SP to update revised date (only creator can call)
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_RevisedDate')
    DROP PROCEDURE usp_Update_RevisedDate
GO
CREATE PROCEDURE usp_Update_RevisedDate
    @TaskDetailsID INT,
    @RevisedDate DATETIME,
    @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    -- Validate: only creator can update revised date
    IF NOT EXISTS (
        SELECT 1 FROM TaskDetails td
        INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
        WHERE td.TaskDetailsID = @TaskDetailsID AND tm.CreatedByLanID = @CreatorLanID
    )
    BEGIN
        RAISERROR('Access denied.', 16, 1);
        RETURN;
    END

    -- Only allow if task is active (not completed/cancelled)
    IF NOT EXISTS (SELECT 1 FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID AND Status NOT IN (4,5))
    BEGIN
        RAISERROR('Revised date can only be set for active tasks.', 16, 1);
        RETURN;
    END

    UPDATE TaskDetails SET RevisedDate = @RevisedDate WHERE TaskDetailsID = @TaskDetailsID;
END
GO

-- Update Get AssignmentDetail to return RevisedDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetail')
    DROP PROCEDURE usp_Get_AssignmentDetail
GO
CREATE PROCEDURE usp_Get_AssignmentDetail @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours, td.RevisedDate,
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

-- Update GetAssignmentDetailForCreator too
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetailForCreator')
    DROP PROCEDURE usp_Get_AssignmentDetailForCreator
GO
CREATE PROCEDURE usp_Get_AssignmentDetailForCreator @TaskDetailsID INT, @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours, td.RevisedDate,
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

-- Update GetAssignedTasks to return RevisedDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignedTasks')
    DROP PROCEDURE usp_Get_AssignedTasks
GO
CREATE PROCEDURE usp_Get_AssignedTasks @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours, td.RevisedDate,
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

PRINT 'Script 21 - Revised Date complete.'
GO
