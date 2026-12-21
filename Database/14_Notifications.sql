-- =============================================
-- 14: Notification Module
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Notifications]'))
BEGIN
    CREATE TABLE [dbo].[Notifications] (
        NotificationId  INT IDENTITY(1,1) PRIMARY KEY,
        ToLanID         VARCHAR(50) NOT NULL,
        FromLanID       VARCHAR(50) NOT NULL,
        Message         VARCHAR(500) NOT NULL,
        LinkUrl         VARCHAR(300) NULL,
        IsRead          BIT DEFAULT 0,
        CreatedOn       DATETIME DEFAULT GETDATE()
    );
    CREATE INDEX IX_Notifications_ToLanID ON Notifications(ToLanID, IsRead, CreatedOn DESC);
    PRINT 'Created Notifications table.'
END
GO

-- Get unread + recent notifications for a user
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_Notifications')
    DROP PROCEDURE usp_Get_Notifications
GO
CREATE PROCEDURE usp_Get_Notifications @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 30 n.NotificationId, n.ToLanID, n.FromLanID,
           e.EmployeeName AS FromName, n.Message, n.LinkUrl, n.IsRead, n.CreatedOn
    FROM Notifications n
    LEFT JOIN EmployeeMaster e ON n.FromLanID = e.LanID
    WHERE n.ToLanID = @LanID
    ORDER BY n.CreatedOn DESC;
END
GO

-- Get unread count
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Get_NotificationCount')
    DROP PROCEDURE usp_Get_NotificationCount
GO
CREATE PROCEDURE usp_Get_NotificationCount @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS UnreadCount FROM Notifications WHERE ToLanID = @LanID AND IsRead = 0;
END
GO

-- Mark single notification as read
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_MarkNotificationRead')
    DROP PROCEDURE usp_MarkNotificationRead
GO
CREATE PROCEDURE usp_MarkNotificationRead @NotificationId INT, @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Notifications SET IsRead = 1 WHERE NotificationId = @NotificationId AND ToLanID = @LanID;
END
GO

-- Mark all as read
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_MarkAllNotificationsRead')
    DROP PROCEDURE usp_MarkAllNotificationsRead
GO
CREATE PROCEDURE usp_MarkAllNotificationsRead @LanID VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Notifications SET IsRead = 1 WHERE ToLanID = @LanID AND IsRead = 0;
END
GO

-- Insert notification
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_Notification')
    DROP PROCEDURE usp_Insert_Notification
GO
CREATE PROCEDURE usp_Insert_Notification
    @ToLanID VARCHAR(50),
    @FromLanID VARCHAR(50),
    @Message VARCHAR(500),
    @LinkUrl VARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Notifications (ToLanID, FromLanID, Message, LinkUrl)
    VALUES (@ToLanID, @FromLanID, @Message, @LinkUrl);
END
GO

PRINT 'Notification module SQL complete.'
GO
