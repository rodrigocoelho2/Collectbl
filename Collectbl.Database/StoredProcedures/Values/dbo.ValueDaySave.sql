/*
    ValueDaySave
    Keeps what an account's collection is worth on a day (the day's last figure wins).
*/
CREATE PROCEDURE [dbo].[ValueDaySave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @Day          DATE,
    @Value        DECIMAL (11, 2),
    @Paid         DECIMAL (11, 2),
    @Items        INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    IF @UserID IS NULL
        RETURN;

    MERGE [dbo].[ValueDay] WITH (HOLDLOCK) AS t
    USING (SELECT @UserID AS [UserID], @Day AS [Day]) AS s
    ON t.[UserID] = s.[UserID] AND t.[Day] = s.[Day]
    WHEN MATCHED THEN
        UPDATE SET [Value] = @Value, [Paid] = @Paid, [Items] = @Items
    WHEN NOT MATCHED THEN
        INSERT ([UserID], [Day], [Value], [Paid], [Items])
        VALUES (@UserID, @Day, @Value, @Paid, @Items);
END
