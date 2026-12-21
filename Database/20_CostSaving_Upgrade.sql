-- =============================================
-- 20: Cost Saving Upgrade
-- Department/SubDepartment tables + CostSaving alter
-- =============================================

-- Department Master
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DepartmentMaster]'))
BEGIN
    CREATE TABLE [dbo].[DepartmentMaster] (
        DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
        DepartmentName VARCHAR(200) NOT NULL,
        IsActive BIT DEFAULT 1
    );
    INSERT INTO DepartmentMaster (DepartmentName) VALUES ('Digital & Technology');
    PRINT 'Created DepartmentMaster.'
END
GO

-- SubDepartment Master
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SubDepartmentMaster]'))
BEGIN
    CREATE TABLE [dbo].[SubDepartmentMaster] (
        SubDepartmentId INT IDENTITY(1,1) PRIMARY KEY,
        DepartmentId INT NOT NULL,
        SubDepartmentName VARCHAR(200) NOT NULL,
        IsActive BIT DEFAULT 1
    );
    INSERT INTO SubDepartmentMaster (DepartmentId, SubDepartmentName) VALUES
    (1, 'Platform & Engineering'),
    (1, 'Core Engineering'),
    (1, 'TSG');
    PRINT 'Created SubDepartmentMaster.'
END
GO

-- Alter CostSaving table — add new columns
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'DepartmentId')
    ALTER TABLE CostSaving ADD DepartmentId INT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'SubDepartmentId')
    ALTER TABLE CostSaving ADD SubDepartmentId INT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'SavingType')
    ALTER TABLE CostSaving ADD SavingType VARCHAR(20) NOT NULL DEFAULT 'OneTime';
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'Description')
    ALTER TABLE CostSaving ADD Description VARCHAR(MAX) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'DateOfRealisation')
    ALTER TABLE CostSaving ADD DateOfRealisation DATETIME NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'Frequency')
    ALTER TABLE CostSaving ADD Frequency VARCHAR(20) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'ProposedDate')
    ALTER TABLE CostSaving ADD ProposedDate DATETIME NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'Period')
    ALTER TABLE CostSaving ADD Period VARCHAR(20) NULL;
GO
PRINT 'CostSaving table altered.'
GO

-- Get Departments
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_Departments')
    DROP PROCEDURE usp_Get_Departments
GO
CREATE PROCEDURE usp_Get_Departments
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DepartmentId, DepartmentName FROM DepartmentMaster WHERE IsActive = 1;
END
GO

-- Get SubDepartments by DepartmentId
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_SubDepartments')
    DROP PROCEDURE usp_Get_SubDepartments
GO
CREATE PROCEDURE usp_Get_SubDepartments @DepartmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SubDepartmentId, SubDepartmentName FROM SubDepartmentMaster WHERE DepartmentId = @DepartmentId AND IsActive = 1;
END
GO

-- Updated Insert SP
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_CostSaving')
    DROP PROCEDURE usp_Insert_CostSaving
GO
CREATE PROCEDURE usp_Insert_CostSaving
    @ProjectName VARCHAR(200),
    @Description VARCHAR(MAX) = NULL,
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @AmountOfSaving DECIMAL(18,2),
    @SavingType VARCHAR(20),
    @Recurrence VARCHAR(20) = NULL,
    @Frequency VARCHAR(20) = NULL,
    @DateOfRealisation DATETIME = NULL,
    @ProposedDate DATETIME = NULL,
    @Period VARCHAR(20) = NULL,
    @DepartmentId INT = NULL,
    @SubDepartmentId INT = NULL,
    @SavedByLanID VARCHAR(50) = NULL,
    @CreatedBy VARCHAR(50),
    @SavingStartsFrom DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO CostSaving (ProjectName, Description, Remarks, YearOfSaving, AmountOfSaving, SavingType, Recurrence, Frequency, DateOfRealisation, ProposedDate, Period, DepartmentId, SubDepartmentId, SavedByLanID, CreatedBy, SavingStartsFrom)
    VALUES (@ProjectName, @Description, @Remarks, @YearOfSaving, @AmountOfSaving, @SavingType, @Recurrence, @Frequency, @DateOfRealisation, @ProposedDate, @Period, @DepartmentId, @SubDepartmentId, @SavedByLanID, @CreatedBy, @SavingStartsFrom);
END
GO

-- Updated Update SP
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_CostSaving')
    DROP PROCEDURE usp_Update_CostSaving
GO
CREATE PROCEDURE usp_Update_CostSaving
    @CostSavingId INT,
    @ProjectName VARCHAR(200),
    @Description VARCHAR(MAX) = NULL,
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @AmountOfSaving DECIMAL(18,2),
    @SavingType VARCHAR(20),
    @Recurrence VARCHAR(20) = NULL,
    @Frequency VARCHAR(20) = NULL,
    @DateOfRealisation DATETIME = NULL,
    @ProposedDate DATETIME = NULL,
    @Period VARCHAR(20) = NULL,
    @DepartmentId INT = NULL,
    @SubDepartmentId INT = NULL,
    @SavedByLanID VARCHAR(50) = NULL,
    @UpdatedBy VARCHAR(50),
    @SavingStartsFrom DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM CostSaving WHERE CostSavingId = @CostSavingId AND CreatedBy = @UpdatedBy)
    BEGIN
        RAISERROR('Access denied.', 16, 1);
        RETURN;
    END
    UPDATE CostSaving SET
        ProjectName = @ProjectName, Description = @Description, Remarks = @Remarks,
        YearOfSaving = @YearOfSaving, AmountOfSaving = @AmountOfSaving, SavingType = @SavingType,
        Recurrence = @Recurrence, Frequency = @Frequency, DateOfRealisation = @DateOfRealisation,
        ProposedDate = @ProposedDate, Period = @Period, DepartmentId = @DepartmentId,
        SubDepartmentId = @SubDepartmentId, SavedByLanID = @SavedByLanID,
        SavingStartsFrom = @SavingStartsFrom, UpdatedBy = @UpdatedBy, UpdatedOn = GETDATE()
    WHERE CostSavingId = @CostSavingId;
END
GO

-- Updated Get My Savings
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MyCostSavings')
    DROP PROCEDURE usp_Get_MyCostSavings
GO
CREATE PROCEDURE usp_Get_MyCostSavings @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName, sb.EmployeeName AS SavedByName,
           d.DepartmentName, sd.SubDepartmentName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    LEFT JOIN DepartmentMaster d ON cs.DepartmentId = d.DepartmentId
    LEFT JOIN SubDepartmentMaster sd ON cs.SubDepartmentId = sd.SubDepartmentId
    WHERE cs.CreatedBy = @LanID AND cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

-- Updated Get All
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AllCostSavings')
    DROP PROCEDURE usp_Get_AllCostSavings
GO
CREATE PROCEDURE usp_Get_AllCostSavings
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName, sb.EmployeeName AS SavedByName,
           d.DepartmentName, sd.SubDepartmentName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    LEFT JOIN DepartmentMaster d ON cs.DepartmentId = d.DepartmentId
    LEFT JOIN SubDepartmentMaster sd ON cs.SubDepartmentId = sd.SubDepartmentId
    WHERE cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

-- Updated Get By ID
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CostSavingById')
    DROP PROCEDURE usp_Get_CostSavingById
GO
CREATE PROCEDURE usp_Get_CostSavingById @CostSavingId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName, sb.EmployeeName AS SavedByName,
           d.DepartmentName, sd.SubDepartmentName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    LEFT JOIN DepartmentMaster d ON cs.DepartmentId = d.DepartmentId
    LEFT JOIN SubDepartmentMaster sd ON cs.SubDepartmentId = sd.SubDepartmentId
    WHERE cs.CostSavingId = @CostSavingId;
END
GO

PRINT 'Script 20 - Cost Saving Upgrade complete.'
GO

-- Fix: Allow NULL in Recurrence column (was NOT NULL from old schema)
ALTER TABLE CostSaving ALTER COLUMN Recurrence VARCHAR(20) NULL;
GO
PRINT 'Fixed Recurrence column to allow NULL.'
GO

-- Add ProposedProjectDetails column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'ProposedProjectDetails')
BEGIN
    ALTER TABLE CostSaving ADD ProposedProjectDetails VARCHAR(MAX) NULL;
    PRINT 'Added ProposedProjectDetails column.'
END
GO

-- Fix SavedByLanID to allow NULL
ALTER TABLE CostSaving ALTER COLUMN SavedByLanID VARCHAR(50) NULL;
GO

-- Re-create Insert SP with ProposedProjectDetails
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_CostSaving')
    DROP PROCEDURE usp_Insert_CostSaving
GO
CREATE PROCEDURE usp_Insert_CostSaving
    @ProjectName VARCHAR(200),
    @Description VARCHAR(MAX) = NULL,
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @AmountOfSaving DECIMAL(18,2),
    @SavingType VARCHAR(20),
    @Recurrence VARCHAR(20) = NULL,
    @Frequency VARCHAR(20) = NULL,
    @DateOfRealisation DATETIME = NULL,
    @ProposedDate DATETIME = NULL,
    @ProposedProjectDetails VARCHAR(MAX) = NULL,
    @Period VARCHAR(20) = NULL,
    @DepartmentId INT = NULL,
    @SubDepartmentId INT = NULL,
    @SavedByLanID VARCHAR(50) = NULL,
    @CreatedBy VARCHAR(50),
    @SavingStartsFrom DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO CostSaving (ProjectName, Description, Remarks, YearOfSaving, AmountOfSaving, SavingType, Recurrence, Frequency, DateOfRealisation, ProposedDate, ProposedProjectDetails, Period, DepartmentId, SubDepartmentId, SavedByLanID, CreatedBy, SavingStartsFrom)
    VALUES (@ProjectName, @Description, @Remarks, @YearOfSaving, @AmountOfSaving, @SavingType, @Recurrence, @Frequency, @DateOfRealisation, @ProposedDate, @ProposedProjectDetails, @Period, @DepartmentId, @SubDepartmentId, @SavedByLanID, @CreatedBy, @SavingStartsFrom);
END
GO

-- Re-create Update SP with ProposedProjectDetails
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_CostSaving')
    DROP PROCEDURE usp_Update_CostSaving
GO
CREATE PROCEDURE usp_Update_CostSaving
    @CostSavingId INT,
    @ProjectName VARCHAR(200),
    @Description VARCHAR(MAX) = NULL,
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @AmountOfSaving DECIMAL(18,2),
    @SavingType VARCHAR(20),
    @Recurrence VARCHAR(20) = NULL,
    @Frequency VARCHAR(20) = NULL,
    @DateOfRealisation DATETIME = NULL,
    @ProposedDate DATETIME = NULL,
    @ProposedProjectDetails VARCHAR(MAX) = NULL,
    @Period VARCHAR(20) = NULL,
    @DepartmentId INT = NULL,
    @SubDepartmentId INT = NULL,
    @SavedByLanID VARCHAR(50) = NULL,
    @UpdatedBy VARCHAR(50),
    @SavingStartsFrom DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM CostSaving WHERE CostSavingId = @CostSavingId AND CreatedBy = @UpdatedBy)
    BEGIN
        RAISERROR('Access denied.', 16, 1);
        RETURN;
    END
    UPDATE CostSaving SET
        ProjectName = @ProjectName, Description = @Description, Remarks = @Remarks,
        YearOfSaving = @YearOfSaving, AmountOfSaving = @AmountOfSaving, SavingType = @SavingType,
        Recurrence = @Recurrence, Frequency = @Frequency, DateOfRealisation = @DateOfRealisation,
        ProposedDate = @ProposedDate, ProposedProjectDetails = @ProposedProjectDetails,
        Period = @Period, DepartmentId = @DepartmentId, SubDepartmentId = @SubDepartmentId,
        SavedByLanID = @SavedByLanID, SavingStartsFrom = @SavingStartsFrom,
        UpdatedBy = @UpdatedBy, UpdatedOn = GETDATE()
    WHERE CostSavingId = @CostSavingId;
END
GO

PRINT 'Final SPs updated with ProposedProjectDetails.'
GO
