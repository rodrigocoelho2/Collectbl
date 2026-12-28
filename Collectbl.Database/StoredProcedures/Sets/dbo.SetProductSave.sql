/*
    SetProductSave
    Says which product prices a game of a set.
*/
CREATE PROCEDURE [dbo].[SetProductSave]
    @EntryKey  VARCHAR (120),
    @ProductID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE [dbo].[SetProduct] WITH (HOLDLOCK) AS t
    USING (SELECT @EntryKey AS [EntryKey]) AS s
    ON t.[EntryKey] = s.[EntryKey]
    WHEN MATCHED THEN
        UPDATE SET [ProductID] = @ProductID
    WHEN NOT MATCHED THEN
        INSERT ([EntryKey], [ProductID]) VALUES (@EntryKey, @ProductID);
END
