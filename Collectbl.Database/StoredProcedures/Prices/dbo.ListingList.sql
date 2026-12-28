/*
    ListingList
    Every listing kept for a product: the ones for sale, the ones that went, and what was said about them.
*/
CREATE PROCEDURE [dbo].[ListingList]
    @ProductID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT [ProductID], [ListingID], [Site], [Title], [Price], [ConditionID], [Url], [Tier], [State], [Reason], [Verdict],
           [FirstSeen], [LastSeen], [GoneAt]
    FROM [dbo].[ProductListing]
    WHERE [ProductID] = @ProductID
    ORDER BY [Price], [ListingID];
END
