-- =============================================
-- 23: Revised Date HISTORY (multiple revisions)
--   - Adds TaskDetailsRevisionHistory table
--   - usp_Update_RevisedDate now logs each revision
--   - Get procs return a delimited RevisionHistory string (oldest -> newest)
-- =============================================

-- 1. History table
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE type = 'U' AND name = 'TaskDetailsRevisionHistory')
BEGIN
    CREATE TABLE TaskDetailsRevisionHistory
    (
        RevisionID     INT IDENTITY(1,1) PRIMARY KEY,
        TaskDetailsID  INT NOT NULL,
        RevisedDate    DATETIME NOT NULL,
        RevisedByLanID VARCHAR(50) NULL,
        RevisedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
        CONSTRAINT FK_RevisionHistory_TaskDetails FOREIGN KEY (TaskDetailsID)
            REFERENCES TaskDetails(TaskDetailsID)
    );
    PRINT 'Created TaskDetailsRevisionHistory.'
END
GO

-- Backfill: seed history from any existing single RevisedDate values
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('TaskDetails') AND name = 'RevisedDate')
BEGIN
    INSERT INTO TaskDetailsRevisionHistory (TaskDetailsID, RevisedDate, RevisedByLanID, RevisedOn)
    SELECT td.TaskDetailsID, td.RevisedDate, NULL, GETDATE()
    FROM TaskDetails td
    WHERE td.RevisedDate IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM TaskDetailsRevisionHistory h WHERE h.TaskDetailsID = td.TaskDetailsID);
    PRINT 'Backfilled existing revised dates into history.'
END
GO

-- 2. Update SP to log each revision, then update current RevisedDate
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

    BEGIN TRAN;
        -- Log the new revision
        INSERT INTO TaskDetailsRevisionHistory (TaskDetailsID, RevisedDate, RevisedByLanID)
        VALUES (@TaskDetailsID, @RevisedDate, @CreatorLanID);

        -- Keep the current (latest) revised date on the row for quick access
        UPDATE TaskDetails SET RevisedDate = @RevisedDate WHERE TaskDetailsID = @TaskDetailsID;
    COMMIT;
END
GO

-- 3. Get AssignmentDetail (single row) - add RevisionHistory delimited string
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
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours,
           (SELECT STRING_AGG(CONVERT(VARCHAR(30), h.RevisedDate, 126), '|')
                   WITHIN GROUP (ORDER BY h.RevisedOn ASC, h.RevisionID ASC)
            FROM TaskDetailsRevisionHistory h WHERE h.TaskDetailsID = td.TaskDetailsID) AS RevisionHistory
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID;
END
GO

-- 4. Get AssignmentDetailForCreator (single row)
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
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours,
           (SELECT STRING_AGG(CONVERT(VARCHAR(30), h.RevisedDate, 126), '|')
                   WITHIN GROUP (ORDER BY h.RevisedOn ASC, h.RevisionID ASC)
            FROM TaskDetailsRevisionHistory h WHERE h.TaskDetailsID = td.TaskDetailsID) AS RevisionHistory
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.TaskDetailsID = @TaskDetailsID AND tm.CreatedByLanID = @CreatorLanID;
END
GO

-- 5. Get AssignedTasks (many rows)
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
           tm.PlannedStartDate, tm.DeadLineDate, tm.Priority, tm.EstimatedHours,
           (SELECT STRING_AGG(CONVERT(VARCHAR(30), h.RevisedDate, 126), '|')
                   WITHIN GROUP (ORDER BY h.RevisedOn ASC, h.RevisionID ASC)
            FROM TaskDetailsRevisionHistory h WHERE h.TaskDetailsID = td.TaskDetailsID) AS RevisionHistory
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    LEFT JOIN EmployeeMaster ce ON tm.CreatedByLanID = ce.LanID
    WHERE td.UserLanID = @UserLanID
    ORDER BY tm.DeadLineDate ASC;
END
GO

-- 6. Get CreatedTasks (second result set = assignees) - add RevisionHistory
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
    ORDER BY tm.CreatedOn DESC;

    SELECT td.TaskDetailsID, td.TaskMasterID, td.UserLanID,
           e.EmployeeName AS UserName, td.Status, s.StatusName, td.RevisedDate,
           (SELECT STRING_AGG(CONVERT(VARCHAR(30), h.RevisedDate, 126), '|')
                   WITHIN GROUP (ORDER BY h.RevisedOn ASC, h.RevisionID ASC)
            FROM TaskDetailsRevisionHistory h WHERE h.TaskDetailsID = td.TaskDetailsID) AS RevisionHistory
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    WHERE tm.CreatedByLanID = @CreatorLanID;
END
GO

PRINT 'Script 23 - Revised Date History complete.'
GO
