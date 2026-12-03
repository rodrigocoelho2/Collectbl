/*
    ProductUpsert
    Finds a product by its key, or adds it, and returns its id. An existing product takes the newer name, cover and
    year when they are given (the catalog may have improved), never loses them.
*/
CREATE PROCEDURE [dbo].[ProductUpsert]
    @ProductKey   VARCHAR (200),
    @Kind         TINYINT,
    @IgdbID       INT,
    @Name         NVARCHAR (300),
    @PlatformKey  VARCHAR (20),
    @Region       TINYINT,
    @Variant      NVARCHAR (80),
    @CoverImageID VARCHAR (64),
    @ReleaseYear  SMALLINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE [dbo].[Product] WITH (HOLDLOCK) AS t
    USING (SELECT @ProductKey AS [ProductKey]) AS s
    ON t.[ProductKey] = s.[ProductKey]
    WHEN MATCHED THEN
        UPDATE SET [Name] = @Name,
                   [CoverImageID] = ISNULL(@CoverImageID, t.[CoverImageID]),
                   [ReleaseYear] = ISNULL(@ReleaseYear, t.[ReleaseYear]),
                   [IgdbID] = ISNULL(@IgdbID, t.[IgdbID])
    WHEN NOT MATCHED THEN
        INSERT ([ProductKey], [Kind], [IgdbID], [Name], [PlatformKey], [Region], [Variant], [CoverImageID], [ReleaseYear])
        VALUES (@ProductKey, @Kind, @IgdbID, @Name, @PlatformKey, @Region, @Variant, @CoverImageID, @ReleaseYear);

    SELECT [ProductID] FROM [dbo].[Product] WHERE [ProductKey] = @ProductKey;
END
