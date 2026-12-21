-- =============================================
-- 13: Add ActualHours to TaskDetails
-- Only adds column + updates the status update SP
-- No existing data affected
-- =============================================

-- Add ActualHours column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('TaskDetails') AND name = 'ActualHours')
BEGIN
    ALTER TABLE TaskDetails ADD ActualHours DECIMAL(5,2) NULL;
    PRINT 'Added ActualHours column to TaskDetails.'
END
GO

-- Update usp_Update_AssignmentStatus to accept and save ActualHours on completion
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_AssignmentStatus')
    DROP PROCEDURE usp_Update_AssignmentStatus
GO
CREATE PROCEDURE usp_Update_AssignmentStatus
    @TaskDetailsID INT,
    @Status INT,
    @Remarks VARCHAR(MAX),
    @Document VARCHAR(500) = NULL,
    @UserLanID VARCHAR(50),
    @ActualHours DECIMAL(5,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- SECURITY: Only assigned user can update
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

    -- If completing, ActualHours is mandatory (can be 0)
    IF @Status = 5 AND @ActualHours IS NULL
    BEGIN
        RAISERROR('Actual Hours is required when completing a task.', 16, 1);
        RETURN;
    END

    -- Update status
    UPDATE TaskDetails
    SET Status = @Status, UpdatedOn = GETDATE(),
        ActualHours = CASE WHEN @Status = 5 THEN @ActualHours ELSE ActualHours END
    WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID;

    -- Insert trail
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @UserLanID, @Status, @Remarks, @Document);
END
GO

-- Update usp_Get_AssignmentDetail to return ActualHours
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetail')
    DROP PROCEDURE usp_Get_AssignmentDetail
GO
CREATE PROCEDURE usp_Get_AssignmentDetail @TaskDetailsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours,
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

-- Update usp_Get_AssignmentDetailForCreator to return ActualHours
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetailForCreator')
    DROP PROCEDURE usp_Get_AssignmentDetailForCreator
GO
CREATE PROCEDURE usp_Get_AssignmentDetailForCreator @TaskDetailsID INT, @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours,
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

-- Also update usp_Get_AssignedTasks to return ActualHours
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignedTasks')
    DROP PROCEDURE usp_Get_AssignedTasks
GO
CREATE PROCEDURE usp_Get_AssignedTasks @UserLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName,
           td.AssignedOn, td.UpdatedOn, td.ActualHours,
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

PRINT 'Script 13 complete. ActualHours feature added.'
GO
