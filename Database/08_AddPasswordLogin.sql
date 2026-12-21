-- =============================================
-- Add Password column to EmployeeMaster
-- For database-based credential login
-- =============================================

-- Add Password column if not exists
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('EmployeeMaster') AND name = 'Password')
BEGIN
    ALTER TABLE EmployeeMaster ADD Password VARCHAR(200) NULL;
    PRINT 'Added Password column to EmployeeMaster.'
END
GO

-- Update existing employees with default password (change as needed)
-- Default password: Pass@123
UPDATE EmployeeMaster SET Password = 'Pass@123' WHERE Password IS NULL;
PRINT 'Set default password for all employees.'
GO

-- =============================================
-- Stored Procedure: usp_Validate_Credentials
-- Validates LanID + Password from database
-- Returns employee row if valid, empty if invalid
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Validate_Credentials')
    DROP PROCEDURE usp_Validate_Credentials
GO

CREATE PROCEDURE usp_Validate_Credentials
    @LanID VARCHAR(50),
    @Password VARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT EmployeeId, LanID, EmployeeName, Email, Designation, 
           Department, ManagerLanID, IsActive, CreatedOn
    FROM EmployeeMaster
    WHERE LanID = @LanID 
      AND Password = @Password 
      AND IsActive = 1;
END
GO

PRINT 'Created usp_Validate_Credentials.'
PRINT ''
PRINT 'DONE. Login credentials are now stored in EmployeeMaster.Password column.'
PRINT 'Default password for all users: Pass@123'
PRINT 'Users can now login with: LanID + Password from database.'
GO
