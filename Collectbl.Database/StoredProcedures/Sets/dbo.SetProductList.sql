/*
    SetProductList
    The products that price the games of the sets nobody has yet, with their price guide.
*/
CREATE PROCEDURE [dbo].[SetProductList]
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT sp.[EntryKey],
           p.[ProductID],
           p.[IgdbID],
           p.[Name],
           p.[CoverImageID],
           p.[ReleaseYear],
           pp.[Loose],
           pp.[Complete],
           pp.[Sealed],
           pp.[CheckedAt]
    FROM [dbo].[SetProduct] sp
    INNER JOIN [dbo].[Product] p ON p.[ProductID] = sp.[ProductID]
    LEFT JOIN [dbo].[ProductPrice] pp ON pp.[ProductID] = p.[ProductID];
END
