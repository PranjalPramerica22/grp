-- =============================================
-- Task Tracker Database - DROP ALL OBJECTS
-- Run this to completely remove the Task Tracker schema
-- WARNING: This is DESTRUCTIVE and IRREVERSIBLE!
-- =============================================

USE [TaskTrackerDB]
GO

PRINT '=== DROPPING ALL TASK TRACKER OBJECTS ==='
PRINT ''

-- Drop Stored Procedures
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_EmployeeByLanId')
    DROP PROCEDURE usp_Get_EmployeeByLanId;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Check_HasDirectReports')
    DROP PROCEDURE usp_Check_HasDirectReports;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardCounts')
    DROP PROCEDURE usp_Get_DashboardCounts;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_DashboardTasksByFilter')
    DROP PROCEDURE usp_Get_DashboardTasksByFilter;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Task')
    DROP PROCEDURE usp_Create_Task;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Create_Assignment')
    DROP PROCEDURE usp_Create_Assignment;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignedTasks')
    DROP PROCEDURE usp_Get_AssignedTasks;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_AssignmentDetail')
    DROP PROCEDURE usp_Get_AssignmentDetail;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Update_AssignmentStatus')
    DROP PROCEDURE usp_Update_AssignmentStatus;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_TaskRemarks')
    DROP PROCEDURE usp_Get_TaskRemarks;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_CreatedTasks')
    DROP PROCEDURE usp_Get_CreatedTasks;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Complete_Task')
    DROP PROCEDURE usp_Complete_Task;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_TeamMembers')
    DROP PROCEDURE usp_Get_TeamMembers;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MemberTasks')
    DROP PROCEDURE usp_Get_MemberTasks;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_MemberTaskTimeline')
    DROP PROCEDURE usp_Get_MemberTaskTimeline;
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_EmployeesForAssignment')
    DROP PROCEDURE usp_Get_EmployeesForAssignment;

PRINT 'All stored procedures dropped.'

-- Drop Tables (in correct order for FK constraints)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetailsTrail]'))
    DROP TABLE [dbo].[TaskDetailsTrail];
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskDetails]'))
    DROP TABLE [dbo].[TaskDetails];
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaskMaster]'))
    DROP TABLE [dbo].[TaskMaster];
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[StatusMaster]'))
    DROP TABLE [dbo].[StatusMaster];
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeeMaster]'))
    DROP TABLE [dbo].[EmployeeMaster];

PRINT 'All tables dropped.'
PRINT ''
PRINT '=== ALL TASK TRACKER OBJECTS REMOVED ==='
PRINT 'To recreate, run scripts 01 through 04 in order.'
GO
