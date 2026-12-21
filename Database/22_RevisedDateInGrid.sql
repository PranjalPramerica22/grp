-- Add RevisedDate to usp_Get_CreatedTasks second result set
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
           e.EmployeeName AS UserName, td.Status, s.StatusName, td.RevisedDate
    FROM TaskDetails td
    INNER JOIN TaskMaster tm ON td.TaskMasterID = tm.TaskMasterID
    INNER JOIN StatusMaster s ON td.Status = s.StatusId
    LEFT JOIN EmployeeMaster e ON td.UserLanID = e.LanID
    WHERE tm.CreatedByLanID = @CreatorLanID;
END
GO

-- Also add RevisedDate to usp_Get_AssignedTasks (already there from script 21, but confirm)
PRINT 'Script 22 complete.'
GO
