-- =============================================
-- 19: Update status SP to handle Status=0 (Remarks Only)
-- and Status=2 when already In Progress (Progress/Add Remark)
-- =============================================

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
        RAISERROR('Task is already completed.', 16, 1);
        RETURN;
    END

    -- If Status=0 (Remarks Only) → just insert trail, don't change task status
    IF @Status = 0
    BEGIN
        INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
        VALUES (@TaskDetailsID, @UserLanID, 0, @Remarks, @Document);
        RETURN;
    END

    -- If completing, ActualHours is mandatory
    IF @Status = 5 AND @ActualHours IS NULL
    BEGIN
        RAISERROR('Actual Hours is required when completing a task.', 16, 1);
        RETURN;
    END

    -- Update status (skip if same status - e.g., Progress while already In Progress)
    DECLARE @CurrentStatus INT;
    SELECT @CurrentStatus = Status FROM TaskDetails WHERE TaskDetailsID = @TaskDetailsID;

    IF @Status != @CurrentStatus
    BEGIN
        UPDATE TaskDetails
        SET Status = @Status, UpdatedOn = GETDATE(),
            ActualHours = CASE WHEN @Status = 5 THEN @ActualHours ELSE ActualHours END
        WHERE TaskDetailsID = @TaskDetailsID AND UserLanID = @UserLanID;
    END
    ELSE IF @Status = 5
    BEGIN
        -- Even if same status (shouldn't happen for 5), update actual hours
        UPDATE TaskDetails
        SET ActualHours = @ActualHours, UpdatedOn = GETDATE()
        WHERE TaskDetailsID = @TaskDetailsID;
    END

    -- Insert trail
    INSERT INTO TaskDetailsTrail (TaskDetailsID, UserLanID, Status, Remarks, Document)
    VALUES (@TaskDetailsID, @UserLanID, @Status, @Remarks, @Document);
END
GO

PRINT 'Script 19 complete - Status flow updated.'
GO

-- Update usp_Get_CreatedTasks to include PlannedStartDate
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CreatedTasks')
    DROP PROCEDURE usp_Get_CreatedTasks
GO
CREATE PROCEDURE usp_Get_CreatedTasks @CreatorLanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT tm.TaskMasterID, tm.ProjectName, tm.TaskToBeDone,
           tm.PlannedStartDate, tm.DeadLineDate,
           tm.Priority, tm.EstimatedHours, tm.Status, s.StatusName,
           tm.CreatedOn, tm.CompletedOn
    FROM TaskMaster tm
    INNER JOIN StatusMaster s ON tm.Status = s.StatusId
    WHERE tm.CreatedByLanID = @CreatorLanID
    ORDER BY tm.DeadLineDate ASC;

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    WHERE tm.CreatedByLanID = @CreatorLanID;
END
GO
