/*
    ListingVerdict
    Keeps what a person said about a listing (0 nothing, 1 it is mine, 2 it is not). Returns 1, or 0 when it isn't kept.
*/
CREATE PROCEDURE [dbo].[ListingVerdict]
    @ProductID INT,
    @ListingID VARCHAR (60),
    @Verdict   TINYINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[ProductListing]
    SET [Verdict] = @Verdict
    WHERE [ProductID] = @ProductID AND [ListingID] = @ListingID;

    SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END;
END
