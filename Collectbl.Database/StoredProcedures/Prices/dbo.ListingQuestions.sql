/*
    ListingQuestions
    For Check: the listings of every product an account owns or wants that has something to ask about (a listing the
    guide isn't sure of and nobody has judged), with the ones that count, so the caller can say what each would change.
*/
CREATE PROCEDURE [dbo].[ListingQuestions]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT l.[ProductID], l.[ListingID], l.[Site], l.[Title], l.[Price], l.[ConditionID], l.[Url], l.[Tier], l.[State], l.[Reason], l.[Verdict],
           l.[FirstSeen], l.[LastSeen], l.[GoneAt]
    FROM [dbo].[ProductListing] l
    WHERE EXISTS (
            SELECT 1
            FROM [dbo].[Item] i
            INNER JOIN [dbo].[User] u ON u.[UserID] = i.[UserID]
            WHERE i.[ProductID] = l.[ProductID] AND u.[UserUniqueID] = @UserUniqueID AND i.[Status] IN (1, 2))
      AND EXISTS (
            SELECT 1
            FROM [dbo].[ProductListing] q
            WHERE q.[ProductID] = l.[ProductID] AND q.[State] = 2 AND q.[Verdict] = 0 AND q.[GoneAt] IS NULL)
      AND (l.[State] = 0 OR (l.[State] = 2 AND l.[Verdict] = 0 AND l.[GoneAt] IS NULL))
    ORDER BY l.[ProductID], l.[Price];
END
