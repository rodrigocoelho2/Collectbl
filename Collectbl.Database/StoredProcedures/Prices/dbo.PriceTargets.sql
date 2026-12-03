/*
    PriceTargets
    The products the price guide should check now: someone owns or wants them, and they were never checked or were
    last checked before @CheckedBefore. Never-checked first, then the oldest; at most @Take.
*/
CREATE PROCEDURE [dbo].[PriceTargets]
    @CheckedBefore DATETIME2 (3),
    @Take          INT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT TOP (@Take)
           p.[ProductID],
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
    WHERE EXISTS (SELECT 1 FROM [dbo].[Item] i WHERE i.[ProductID] = p.[ProductID] AND i.[Status] IN (1, 2))
      AND (pp.[CheckedAt] IS NULL OR pp.[CheckedAt] < @CheckedBefore)
    ORDER BY CASE WHEN pp.[CheckedAt] IS NULL THEN 0 ELSE 1 END, pp.[CheckedAt], p.[ProductID];
END
