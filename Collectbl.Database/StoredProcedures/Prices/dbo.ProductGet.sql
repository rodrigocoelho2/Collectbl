/*
    ProductGet
    One product, as the price guide needs it.
*/
CREATE PROCEDURE [dbo].[ProductGet]
    @ProductID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT p.[ProductID],
           p.[ProductKey],
           p.[Kind],
           p.[Name],
           p.[PlatformKey],
           p.[Region],
           p.[Variant],
           p.[SearchQuery],
           pp.[CheckedAt]
    FROM [dbo].[Product] p
    LEFT JOIN [dbo].[ProductPrice] pp ON pp.[ProductID] = p.[ProductID]
    WHERE p.[ProductID] = @ProductID;
END
