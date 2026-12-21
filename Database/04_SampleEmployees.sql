-- =============================================
-- Task Tracker Database - Sample Employees
-- =============================================

USE [TaskTrackerDB]
GO

-- Insert sample employees (adjust LanIDs to match your environment)
IF NOT EXISTS (SELECT 1 FROM EmployeeMaster WHERE LanID = 'P040611')
BEGIN
    INSERT INTO EmployeeMaster (LanID, EmployeeName, Email, Designation, Department, ManagerLanID, IsActive)
    VALUES
    ('P040611', 'John Manager', 'john.manager@company.com', 'Senior Manager', 'IT', NULL, 1),
    ('P040612', 'Alice Developer', 'alice.dev@company.com', 'Software Engineer', 'IT', 'P040611', 1),
    ('P040613', 'Bob Analyst', 'bob.analyst@company.com', 'Business Analyst', 'IT', 'P040611', 1),
    ('P040614', 'Carol Tester', 'carol.tester@company.com', 'QA Engineer', 'IT', 'P040611', 1),
    ('P040615', 'Dave Designer', 'dave.designer@company.com', 'UI/UX Designer', 'IT', 'P040611', 1),
    ('P040616', 'Eve Lead', 'eve.lead@company.com', 'Tech Lead', 'IT', 'P040611', 1),
    ('P040617', 'Frank Intern', 'frank.intern@company.com', 'Intern', 'IT', 'P040616', 1),
    ('P040618', 'Grace Junior', 'grace.junior@company.com', 'Junior Developer', 'IT', 'P040616', 1);

    PRINT 'Sample employees inserted successfully.'
END
ELSE
BEGIN
    PRINT 'Sample data already exists. Skipping.'
END
GO
