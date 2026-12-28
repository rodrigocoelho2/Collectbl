/*
    PriceSave
    Keeps what a check of the price guide found. With @Problem set (the check failed), only the time of the try and
    the problem are kept: the prices found before stay. Otherwise the prices replace the old ones and the day's row of
    the price history is written (the day's last check wins). @Checked = 0: worked out again from the listings kept, eBay wasn't asked.
*/
CREATE PROCEDURE [dbo].[PriceSave]
    @ProductID     INT,
    @Loose         DECIMAL (9, 2),
    @LooseCount    SMALLINT,
    @Complete      DECIMAL (9, 2),
    @CompleteCount SMALLINT,
    @Sealed        DECIMAL (9, 2),
    @SealedCount   SMALLINT,
    @Currency      CHAR (3),
    @Marketplace   VARCHAR (20),
    @Query         NVARCHAR (200),
    @Listings      NVARCHAR (MAX),
    @Problem       NVARCHAR (300),
    @Day           DATE,
    @Checked       BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF @Problem IS NOT NULL
    BEGIN
        MERGE [dbo].[ProductPrice] WITH (HOLDLOCK) AS t
        USING (SELECT @ProductID AS [ProductID]) AS s
        ON t.[ProductID] = s.[ProductID]
        WHEN MATCHED THEN
            UPDATE SET [CheckedAt] = SYSUTCDATETIME(), [Problem] = @Problem, [Query] = @Query, [Marketplace] = @Marketplace
        WHEN NOT MATCHED THEN
            INSERT ([ProductID], [Currency], [Marketplace], [Query], [Problem])
            VALUES (@ProductID, @Currency, @Marketplace, @Query, @Problem);
    END
    ELSE
    BEGIN
        MERGE [dbo].[ProductPrice] WITH (HOLDLOCK) AS t
        USING (SELECT @ProductID AS [ProductID]) AS s
        ON t.[ProductID] = s.[ProductID]
        WHEN MATCHED THEN
            UPDATE SET [Loose] = @Loose, [LooseCount] = @LooseCount,
                       [Complete] = @Complete, [CompleteCount] = @CompleteCount,
                       [Sealed] = @Sealed, [SealedCount] = @SealedCount,
                       [Currency] = @Currency, [Marketplace] = @Marketplace, [Query] = @Query, [Listings] = @Listings,
                       [CheckedAt] = CASE WHEN @Checked = 1 THEN SYSUTCDATETIME() ELSE t.[CheckedAt] END,
                       [PricedAt] = CASE WHEN COALESCE(@Loose, @Complete, @Sealed) IS NULL THEN t.[PricedAt] ELSE SYSUTCDATETIME() END,
                       [Problem] = NULL
        WHEN NOT MATCHED THEN
            INSERT ([ProductID], [Loose], [LooseCount], [Complete], [CompleteCount], [Sealed], [SealedCount],
                    [Currency], [Marketplace], [Query], [Listings], [PricedAt])
            VALUES (@ProductID, @Loose, @LooseCount, @Complete, @CompleteCount, @Sealed, @SealedCount,
                    @Currency, @Marketplace, @Query, @Listings,
                    CASE WHEN COALESCE(@Loose, @Complete, @Sealed) IS NULL THEN NULL ELSE SYSUTCDATETIME() END);

        IF COALESCE(@Loose, @Complete, @Sealed) IS NOT NULL
        BEGIN
            MERGE [dbo].[ProductPriceDay] WITH (HOLDLOCK) AS t
            USING (SELECT @ProductID AS [ProductID], @Day AS [Day]) AS s
            ON t.[ProductID] = s.[ProductID] AND t.[Day] = s.[Day]
            WHEN MATCHED THEN
                UPDATE SET [Loose] = @Loose, [Complete] = @Complete, [Sealed] = @Sealed
            WHEN NOT MATCHED THEN
                INSERT ([ProductID], [Day], [Loose], [Complete], [Sealed])
                VALUES (@ProductID, @Day, @Loose, @Complete, @Sealed);
        END
    END

    COMMIT TRANSACTION;
END
