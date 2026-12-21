-- =============================================
-- 16: Fix notification links
-- Modify usp_Create_Assignment to return TaskDetailsID
-- =============================================

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Assignment')
    DROP PROCEDURE usp_Create_Assignment
GO
CREATE PROCEDURE usp_Create_Assignment
    @TaskMasterID INT,
    @UserLanID VARCHAR(50),
    @AssignedBy VARCHAR(50),
    @TaskDetailsID INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO TaskDetails (TaskMasterID, UserLanID, Status)
    VALUES (@TaskMasterID, @UserLanID, 1);
    SET @TaskDetailsID = SCOPE_IDENTITY();
END
GO

-- Fix existing notifications with bad links
UPDATE Notifications SET LinkUrl = '/AssignedTasks'
WHERE LinkUrl IS NULL OR LinkUrl = '' OR LinkUrl = '#';
GO

PRINT 'Script 16 complete.'
GO
