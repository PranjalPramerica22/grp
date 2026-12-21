-- =============================================
-- Task Tracker Database - Seed Status Master
-- =============================================

USE [TaskTrackerDB]
GO

IF NOT EXISTS (SELECT 1 FROM StatusMaster)
BEGIN
    INSERT INTO StatusMaster (StatusId, StatusName) VALUES
    (1, 'Pending'),
    (2, 'In Progress'),
    (3, 'Needs Review'),
    (4, 'Cancelled'),
    (5, 'Completed');

    PRINT 'StatusMaster seeded successfully.'
END
ELSE
BEGIN
    PRINT 'StatusMaster already has data. Skipping seed.'
END
GO
