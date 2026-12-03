/*
    ValueHistory
    What an account's collection was worth on every day since @From, oldest first.
*/
CREATE PROCEDURE [dbo].[ValueHistory]
    @UserUniqueID UNIQUEIDENTIFIER,
    @From         DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT v.[Day], v.[Value], v.[Paid], v.[Items]
    FROM [dbo].[ValueDay] v
    INNER JOIN [dbo].[User] u ON u.[UserID] = v.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID AND v.[Day] >= @From
    ORDER BY v.[Day];
END
