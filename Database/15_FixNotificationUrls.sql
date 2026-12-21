-- Fix existing notification URLs that used TaskMasterID instead of TaskDetailsID
-- Safe: only updates LinkUrl column, no data loss

-- Fix "assigned you a new task" links → point to /AssignedTasks
UPDATE Notifications
SET LinkUrl = '/AssignedTasks'
WHERE Message LIKE '%assigned you a new task%'
  AND LinkUrl LIKE '/AssignedTasks/Details/%';

-- Fix "Final Completed" links
UPDATE Notifications
SET LinkUrl = '/AssignedTasks'
WHERE Message LIKE '%Final Completed%'
  AND LinkUrl NOT LIKE '/AssignedTasks';

PRINT 'Fixed notification URLs.'
GO
