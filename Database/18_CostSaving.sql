-- =============================================
-- 18: Cost Saving Module
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CostSaving]'))
BEGIN
    CREATE TABLE [dbo].[CostSaving] (
        CostSavingId    INT IDENTITY(1,1) PRIMARY KEY,
        ProjectName     VARCHAR(200) NOT NULL,
        Remarks         VARCHAR(MAX) NULL,
        YearOfSaving    INT NOT NULL,
        SavingStartsFrom DATETIME NOT NULL,
        AmountOfSaving  DECIMAL(18,2) NOT NULL,
        Recurrence      VARCHAR(20) NOT NULL DEFAULT 'OneTime',
        CreatedBy       VARCHAR(50) NOT NULL,
        CreatedOn       DATETIME DEFAULT GETDATE(),
        UpdatedBy       VARCHAR(50) NULL,
        UpdatedOn       DATETIME NULL,
        IsActive        BIT DEFAULT 1
    );
    PRINT 'Created CostSaving table.'
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'Recurrence')
    BEGIN
        ALTER TABLE CostSaving ADD Recurrence VARCHAR(20) NOT NULL DEFAULT 'OneTime';
        PRINT 'Added Recurrence column.'
    END
END
GO

-- Insert
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_CostSaving')
    DROP PROCEDURE usp_Insert_CostSaving
GO
CREATE PROCEDURE usp_Insert_CostSaving
    @ProjectName VARCHAR(200),
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @SavingStartsFrom DATETIME,
    @AmountOfSaving DECIMAL(18,2),
    @Recurrence VARCHAR(20),
    @CreatedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO CostSaving (ProjectName, Remarks, YearOfSaving, SavingStartsFrom, AmountOfSaving, Recurrence, CreatedBy)
    VALUES (@ProjectName, @Remarks, @YearOfSaving, @SavingStartsFrom, @AmountOfSaving, @Recurrence, @CreatedBy);
END
GO

-- Update (only by creator)
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_CostSaving')
    DROP PROCEDURE usp_Update_CostSaving
GO
CREATE PROCEDURE usp_Update_CostSaving
    @CostSavingId INT,
    @ProjectName VARCHAR(200),
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @SavingStartsFrom DATETIME,
    @AmountOfSaving DECIMAL(18,2),
    @Recurrence VARCHAR(20),
    @UpdatedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM CostSaving WHERE CostSavingId = @CostSavingId AND CreatedBy = @UpdatedBy)
    BEGIN
        RAISERROR('Access denied.', 16, 1);
        RETURN;
    END

    UPDATE CostSaving
    SET ProjectName = @ProjectName, Remarks = @Remarks, YearOfSaving = @YearOfSaving,
        SavingStartsFrom = @SavingStartsFrom, AmountOfSaving = @AmountOfSaving,
        Recurrence = @Recurrence, UpdatedBy = @UpdatedBy, UpdatedOn = GETDATE()
    WHERE CostSavingId = @CostSavingId;
END
GO

-- Get My Savings
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MyCostSavings')
    DROP PROCEDURE usp_Get_MyCostSavings
GO
CREATE PROCEDURE usp_Get_MyCostSavings @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    WHERE cs.CreatedBy = @LanID AND cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

-- Get All Savings
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AllCostSavings')
    DROP PROCEDURE usp_Get_AllCostSavings
GO
CREATE PROCEDURE usp_Get_AllCostSavings
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    WHERE cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

-- Get single by ID
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CostSavingById')
    DROP PROCEDURE usp_Get_CostSavingById
GO
CREATE PROCEDURE usp_Get_CostSavingById @CostSavingId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    WHERE cs.CostSavingId = @CostSavingId;
END
GO

PRINT 'Script 18 - Cost Saving module complete.'
GO

-- Add SavedByLanID column (the person this saving is attributed to)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CostSaving') AND name = 'SavedByLanID')
BEGIN
    ALTER TABLE CostSaving ADD SavedByLanID VARCHAR(50) NULL;
    PRINT 'Added SavedByLanID column.'
END
GO

-- Update Insert SP to include SavedByLanID
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_CostSaving')
    DROP PROCEDURE usp_Insert_CostSaving
GO
CREATE PROCEDURE usp_Insert_CostSaving
    @ProjectName VARCHAR(200),
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @SavingStartsFrom DATETIME,
    @AmountOfSaving DECIMAL(18,2),
    @Recurrence VARCHAR(20),
    @SavedByLanID VARCHAR(50) = NULL,
    @CreatedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO CostSaving (ProjectName, Remarks, YearOfSaving, SavingStartsFrom, AmountOfSaving, Recurrence, SavedByLanID, CreatedBy)
    VALUES (@ProjectName, @Remarks, @YearOfSaving, @SavingStartsFrom, @AmountOfSaving, @Recurrence, @SavedByLanID, @CreatedBy);
END
GO

-- Update Update SP
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_CostSaving')
    DROP PROCEDURE usp_Update_CostSaving
GO
CREATE PROCEDURE usp_Update_CostSaving
    @CostSavingId INT,
    @ProjectName VARCHAR(200),
    @Remarks VARCHAR(MAX) = NULL,
    @YearOfSaving INT,
    @SavingStartsFrom DATETIME,
    @AmountOfSaving DECIMAL(18,2),
    @Recurrence VARCHAR(20),
    @SavedByLanID VARCHAR(50) = NULL,
    @UpdatedBy VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM CostSaving WHERE CostSavingId = @CostSavingId AND CreatedBy = @UpdatedBy)
    BEGIN
        RAISERROR('Access denied.', 16, 1);
        RETURN;
    END
    UPDATE CostSaving
    SET ProjectName = @ProjectName, Remarks = @Remarks, YearOfSaving = @YearOfSaving,
        SavingStartsFrom = @SavingStartsFrom, AmountOfSaving = @AmountOfSaving,
        Recurrence = @Recurrence, SavedByLanID = @SavedByLanID,
        UpdatedBy = @UpdatedBy, UpdatedOn = GETDATE()
    WHERE CostSavingId = @CostSavingId;
END
GO

-- Update Get SPs to include SavedByLanID + SavedByName
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MyCostSavings')
    DROP PROCEDURE usp_Get_MyCostSavings
GO
CREATE PROCEDURE usp_Get_MyCostSavings @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName,
           sb.EmployeeName AS SavedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    WHERE cs.CreatedBy = @LanID AND cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AllCostSavings')
    DROP PROCEDURE usp_Get_AllCostSavings
GO
CREATE PROCEDURE usp_Get_AllCostSavings
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName,
           sb.EmployeeName AS SavedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    WHERE cs.IsActive = 1
    ORDER BY cs.CreatedOn DESC;
END
GO

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CostSavingById')
    DROP PROCEDURE usp_Get_CostSavingById
GO
CREATE PROCEDURE usp_Get_CostSavingById @CostSavingId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cs.*, e.EmployeeName AS CreatedByName,
           sb.EmployeeName AS SavedByName
    FROM CostSaving cs
    LEFT JOIN EmployeeMaster e ON cs.CreatedBy = e.LanID
    LEFT JOIN EmployeeMaster sb ON cs.SavedByLanID = sb.LanID
    WHERE cs.CostSavingId = @CostSavingId;
END
GO

PRINT 'CostSaving SavedByLanID update complete.'
GO
