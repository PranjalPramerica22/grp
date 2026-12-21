-- =============================================
-- REVERT SCRIPT for 12_Production_Safe_Update.sql
-- Run this ONLY if you need to undo the changes
-- =============================================

-- 1. Drop ErrorLog table
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ErrorLog]'))
BEGIN
    DROP TABLE [dbo].[ErrorLog];
    PRINT 'Dropped ErrorLog table.'
END
GO

-- 2. Drop usp_Insert_ErrorLog
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_ErrorLog')
BEGIN
    DROP PROCEDURE usp_Insert_ErrorLog;
    PRINT 'Dropped usp_Insert_ErrorLog.'
END
GO

-- 3. Restore original usp_Get_DashboardCounts (without InProgressCount)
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
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 5) AS CompletedCount,
        (SELECT COUNT(*) FROM TaskDetails td
         INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
         WHERE td.UserLanID = @LanID AND td.Status NOT IN (4,5)
         AND tm.DeadLineDate < GETDATE()) AS OverdueCount,
        (SELECT COUNT(*) FROM TaskDetails WHERE UserLanID = @LanID AND Status = 3) AS NeedsReviewCount;
END
GO
PRINT 'Reverted usp_Get_DashboardCounts to original.'
GO

-- 4. Restore original usp_Get_DashboardTasksByFilter (without inprogress filter)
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
PRINT 'Reverted usp_Get_DashboardTasksByFilter to original.'
GO

PRINT ''
PRINT 'REVERT COMPLETE. All changes from script 12 have been undone.'
GO
