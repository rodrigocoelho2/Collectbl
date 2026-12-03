/*
    ItemGet
    One item of an account, with its product, its price guide (and the listings it came from) and the guide as it was
    on @Since. No row when the item isn't the account's.
*/
CREATE PROCEDURE [dbo].[ItemGet]
    @UserUniqueID UNIQUEIDENTIFIER,
    @ItemID       BIGINT,
    @Since        DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT i.[ItemID],
           i.[ProductID],
           i.[Status],
           i.[HasItem],
           i.[HasBox],
           i.[HasManual],
           i.[HasExtras],
           i.[IsSealed],
           i.[Condition],
           i.[PaidPrice],
           i.[PaidOn],
           i.[BoughtFrom],
           i.[Location],
           i.[Notes],
           i.[ManualValue],
           i.[TargetPrice],
           i.[AddedAt],
           i.[UpdatedAt],
           p.[ProductKey],
           p.[Kind],
           p.[IgdbID],
           p.[Name],
           p.[PlatformKey],
           p.[Region],
           p.[Variant],
           p.[CoverImageID],
           p.[ReleaseYear],
           p.[SearchQuery],
           pp.[Loose],
           pp.[LooseCount],
           pp.[Complete],
           pp.[CompleteCount],
           pp.[Sealed],
           pp.[SealedCount],
           pp.[Currency],
           pp.[CheckedAt],
           pp.[PricedAt],
           pp.[Problem],
           pp.[Marketplace],
           pp.[Query],
           pp.[Listings],
           d.[Loose] AS [LooseThen],
           d.[Complete] AS [CompleteThen],
           d.[Sealed] AS [SealedThen]
    FROM [dbo].[Item] i
    INNER JOIN [dbo].[User] u ON u.[UserID] = i.[UserID]
    INNER JOIN [dbo].[Product] p ON p.[ProductID] = i.[ProductID]
    LEFT JOIN [dbo].[ProductPrice] pp ON pp.[ProductID] = p.[ProductID]
    OUTER APPLY (
        SELECT TOP (1) ppd.[Loose], ppd.[Complete], ppd.[Sealed]
        FROM [dbo].[ProductPriceDay] ppd
        WHERE ppd.[ProductID] = p.[ProductID] AND ppd.[Day] <= @Since
        ORDER BY ppd.[Day] DESC
    ) d
    WHERE u.[UserUniqueID] = @UserUniqueID AND i.[ItemID] = @ItemID;
END
