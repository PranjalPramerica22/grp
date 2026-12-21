-- =============================================
-- Task Tracker Database - REVERT / CLEAN ALL DATA
-- Run this to remove all sample data and reset the database
-- =============================================

USE [TaskTrackerDB]
GO

PRINT 'Starting data revert...'

-- Delete in correct order (child tables first due to FK constraints)
DELETE FROM TaskDetailsTrail;
PRINT 'Cleared TaskDetailsTrail.'

DELETE FROM TaskDetails;
PRINT 'Cleared TaskDetails.'

DELETE FROM TaskMaster;
PRINT 'Cleared TaskMaster.'

DELETE FROM EmployeeMaster;
PRINT 'Cleared EmployeeMaster.'

-- Reset identity seeds
DBCC CHECKIDENT ('TaskDetailsTrail', RESEED, 0);
DBCC CHECKIDENT ('TaskDetails', RESEED, 0);
DBCC CHECKIDENT ('TaskMaster', RESEED, 0);
DBCC CHECKIDENT ('EmployeeMaster', RESEED, 0);

PRINT 'Identity seeds reset.'
PRINT 'All data reverted successfully. Database is clean.'
GO
