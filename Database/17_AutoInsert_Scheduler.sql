-- =============================================
-- 17: Auto-insert employee SP
-- =============================================

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_Employee')
    DROP PROCEDURE usp_Insert_Employee
GO
CREATE PROCEDURE usp_Insert_Employee
    @LanID VARCHAR(50),
    @EmployeeName VARCHAR(200),
    @Email VARCHAR(200) = NULL,
    @Designation VARCHAR(100) = NULL,
    @Department VARCHAR(100) = NULL,
    @ManagerLanID VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Only insert if not already exists
    IF NOT EXISTS (SELECT 1 FROM EmployeeMaster WHERE LanID = @LanID)
    BEGIN
        INSERT INTO EmployeeMaster (LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive)
        VALUES (@LanID, @EmployeeName, @Email, @Designation, @Department, @ManagerLanID, 1);
    END
END
GO

PRINT 'Script 17 complete.'
GO
