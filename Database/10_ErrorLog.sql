-- =============================================
-- 10: Error Logging Table & Stored Procedure
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ErrorLog]'))
BEGIN
    CREATE TABLE [dbo].[ErrorLog] (
        ErrorLogId      INT IDENTITY(1,1) PRIMARY KEY,
        ErrorDate       DATETIME DEFAULT GETDATE(),
        UserLanID       VARCHAR(50) NULL,
        RequestPath     VARCHAR(500) NULL,
        QueryString     VARCHAR(1000) NULL,
        HttpMethod      VARCHAR(10) NULL,
        Controller      VARCHAR(100) NULL,
        Action          VARCHAR(100) NULL,
        ExceptionType   VARCHAR(200) NULL,
        ErrorMessage    VARCHAR(MAX) NULL,
        StackTrace      VARCHAR(MAX) NULL,
        InnerException  VARCHAR(MAX) NULL,
        MachineName     VARCHAR(100) NULL,
        IPAddress       VARCHAR(50) NULL
    );
    PRINT 'Created ErrorLog table.'
END
GO

IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'usp_Insert_ErrorLog')
    DROP PROCEDURE usp_Insert_ErrorLog
GO
CREATE PROCEDURE usp_Insert_ErrorLog
    @UserLanID VARCHAR(50) = NULL,
    @RequestPath VARCHAR(500) = NULL,
    @QueryString VARCHAR(1000) = NULL,
    @HttpMethod VARCHAR(10) = NULL,
    @Controller VARCHAR(100) = NULL,
    @Action VARCHAR(100) = NULL,
    @ExceptionType VARCHAR(200) = NULL,
    @ErrorMessage VARCHAR(MAX) = NULL,
    @StackTrace VARCHAR(MAX) = NULL,
    @InnerException VARCHAR(MAX) = NULL,
    @MachineName VARCHAR(100) = NULL,
    @IPAddress VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO ErrorLog (UserLanID, RequestPath, QueryString, HttpMethod, Controller, Action,
                         ExceptionType, ErrorMessage, StackTrace, InnerException, MachineName, IPAddress)
    VALUES (@UserLanID, @RequestPath, @QueryString, @HttpMethod, @Controller, @Action,
            @ExceptionType, @ErrorMessage, @StackTrace, @InnerException, @MachineName, @IPAddress);
END
GO

PRINT 'Error logging setup complete.'
GO
