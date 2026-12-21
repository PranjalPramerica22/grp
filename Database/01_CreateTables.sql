-- =============================================
-- Task Tracker Database - Create Tables
-- =============================================

USE [TaskTrackerDB]
GO

-- Employee Master
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeeMaster]'))
BEGIN
    CREATE TABLE [dbo].[EmployeeMaster] (
        EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
        LanID VARCHAR(50) NOT NULL UNIQUE,
        EmployeeName VARCHAR(200) NOT NULL,
        Email VARCHAR(200),
        Designation VARCHAR(100),
        Department VARCHAR(100),
        ManagerLanID VARCHAR(50) NULL,
        IsActive BIT DEFAULT 1,
        CreatedOn DATETIME DEFAULT GETDATE()
    );
END
GO

-- Status Master
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[StatusMaster]'))
BEGIN
    CREATE TABLE [dbo].[StatusMaster] (
        StatusId INT PRIMARY KEY,
        StatusName VARCHAR(50) NOT NULL
    );
END
GO

-- Task Master
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskMaster]'))
BEGIN
    CREATE TABLE [dbo].[TaskMaster] (
        TaskMasterID INT IDENTITY(1,1) PRIMARY KEY,
        ProjectName VARCHAR(200) NOT NULL,
        TaskToBeDone VARCHAR(MAX) NOT NULL,
        CreatedByLanID VARCHAR(50) NOT NULL REFERENCES EmployeeMaster(LanID),
        DeadLineDate DATETIME NOT NULL,
        Priority VARCHAR(20) NOT NULL,
        EstimatedHours DECIMAL(5,2) NULL,
        Status INT NOT NULL DEFAULT 1 REFERENCES StatusMaster(StatusId),
        CreatedOn DATETIME DEFAULT GETDATE(),
        UpdatedOn DATETIME NULL,
        CompletedOn DATETIME NULL
    );
END
GO

-- Task Details (Assignments)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetails]'))
BEGIN
    CREATE TABLE [dbo].[TaskDetails] (
        TaskDetailsID INT IDENTITY(1,1) PRIMARY KEY,
        TaskMasterID INT NOT NULL REFERENCES TaskMaster(TaskMasterID),
        UserLanID VARCHAR(50) NOT NULL REFERENCES EmployeeMaster(LanID),
        Status INT NOT NULL DEFAULT 1 REFERENCES StatusMaster(StatusId),
        AssignedOn DATETIME DEFAULT GETDATE(),
        UpdatedOn DATETIME NULL
    );
END
GO

-- Task Details Trail (Remarks/History)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetailsTrail]'))
BEGIN
    CREATE TABLE [dbo].[TaskDetailsTrail] (
        TaskDetailsTrailId INT IDENTITY(1,1) PRIMARY KEY,
        TaskDetailsID INT NOT NULL REFERENCES TaskDetails(TaskDetailsID),
        UserLanID VARCHAR(50) NOT NULL,
        Status INT NOT NULL REFERENCES StatusMaster(StatusId),
        Remarks VARCHAR(MAX) NOT NULL,
        Document VARCHAR(500) NULL,
        CreatedOn DATETIME DEFAULT GETDATE()
    );
END
GO

PRINT 'All tables created successfully.'
GO
