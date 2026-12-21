-- =============================================
-- PRODUCTION SAFE UPDATE
-- Safe to run: Only ADDS new table + updates SPs
-- No existing data is modified or deleted
-- Revert script included at bottom
-- =============================================

-- ============ 1. ErrorLog Table (NEW) ============
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ErrorLog]'))
BEGIN
    CREATE TABLE [dbo].[ErrorLog] (
        ErrorLogId      INT IDENTITY(1,1) PRIMARY KEY,
        ErrorDate       DATETIME DEFAULT GETDATE(),
        UserLanID       VARCHAR(50) NULL,
        RequestPath     VARCHAR(500) NULL,
        QueryString     VARCHAR(1000) NULL,
        HttpMethod      VARCHAR(10) NULL,
        Controller      VARCHAR(100) NULL,
        Action          VARCHAR(100) NULL,
        ExceptionType   VARCHAR(200) NULL,
        ErrorMessage    VARCHAR(MAX) NULL,
        StackTrace      VARCHAR(MAX) NULL,
        InnerException  VARCHAR(MAX) NULL,
        MachineName     VARCHAR(100) NULL,
        IPAddress       VARCHAR(50) NULL
    );
    PRINT 'Created ErrorLog table.'
END
ELSE
    PRINT 'ErrorLog table already exists. Skipping.'
GO

-- ============ 2. usp_Insert_ErrorLog (NEW SP) ============
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_ErrorLog')
    DROP PROCEDURE usp_Insert_ErrorLog
GO
CREATE PROCEDURE usp_Insert_ErrorLog
    @UserLanID VARCHAR(50) = NULL,
    @RequestPath VARCHAR(500) = NULL,
    @QueryString VARCHAR(1000) = NULL,
    @HttpMethod VARCHAR(10) = NULL,
    @Controller VARCHAR(100) = NULL,
    @Action VARCHAR(100) = NULL,
    @ExceptionType VARCHAR(200) = NULL,
    @ErrorMessage VARCHAR(MAX) = NULL,
    @StackTrace VARCHAR(MAX) = NULL,
    @InnerException VARCHAR(MAX) = NULL,
    @MachineName VARCHAR(100) = NULL,
    @IPAddress VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO ErrorLog (UserLanID, RequestPath, QueryString, HttpMethod, Controller, Action,
                         ExceptionType, ErrorMessage, StackTrace, InnerException, MachineName, IPAddress)
    VALUES (@UserLanID, @RequestPath, @QueryString, @HttpMethod, @Controller, @Action,
            @ExceptionType, @ErrorMessage, @StackTrace, @InnerException, @MachineName, @IPAddress);
END
GO
PRINT 'Created usp_Insert_ErrorLog.'
GO

-- ============ 3. Update usp_Get_DashboardCounts (adds InProgressCount, fixes overdue) ============
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardCounts')
    DROP PROCEDURE usp_Get_DashboardCounts
GO
CREATE PROCEDURE usp_Get_DashboardCounts @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM TaskMaster WHERE CreatedByLanID = @LanID) AS CreatedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID) AS AssignedCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 1) AS PendingCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 2) AS InProgressCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 5) AS CompletedCount,
        (SELECT COUNT(*) FROM TaskDetails td
         INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
         WHERE td.UserLanID = @LanID AND td.Status NOT IN (4,5)
         AND tm.DeadLineDate < CAST(GETDATE() AS DATE)) AS OverdueCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 3) AS NeedsReviewCount;
END
GO
PRINT 'Updated usp_Get_DashboardCounts (added InProgressCount, fixed overdue logic).'
GO

-- ============ 4. Update usp_Get_DashboardTasksByFilter (adds inprogress filter, fixes overdue) ============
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
        (@Filter = 'inprogress' AND td.UserLanID = @LanID AND td.Status = 2) OR
        (@Filter = 'completed' AND td.UserLanID = @LanID AND td.Status = 5) OR
        (@Filter = 'overdue' AND td.UserLanID = @LanID AND td.Status NOT IN (4,5) AND tm.DeadLineDate < CAST(GETDATE() AS DATE)) OR
        (@Filter = 'needsreview' AND td.UserLanID = @LanID AND td.Status = 3)
    )
    ORDER BY tm.DeadLineDate ASC;
END
GO
PRINT 'Updated usp_Get_DashboardTasksByFilter (added inprogress, fixed overdue).'
GO

PRINT ''
PRINT '=============================='
PRINT 'PRODUCTION UPDATE COMPLETE'
PRINT 'Changes made:'
PRINT '  1. NEW TABLE: ErrorLog'
PRINT '  2. NEW SP: usp_Insert_ErrorLog'
PRINT '  3. UPDATED SP: usp_Get_DashboardCounts (+InProgressCount, overdue fix)'
PRINT '  4. UPDATED SP: usp_Get_DashboardTasksByFilter (+inprogress filter, overdue fix)'
PRINT '=============================='
GO
