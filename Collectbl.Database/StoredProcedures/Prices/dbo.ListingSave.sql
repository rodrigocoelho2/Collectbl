/*
    ListingSave
    Keeps the listings of a check. @Rows is a JSON array of what is for sale now, with what the guide did with each;
    @Gone is a JSON array of the ids that are no longer for sale. What a person said about a listing is never touched.
    Listings not seen for 120 days are dropped, unless someone said something about them.
*/
CREATE PROCEDURE [dbo].[ListingSave]
    @ProductID INT,
    @Rows      NVARCHAR (MAX),
    @Gone      NVARCHAR (MAX),
    @Seen      BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2 (3) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    MERGE [dbo].[ProductListing] WITH (HOLDLOCK) AS t
    USING (
        SELECT [ListingID], [Site], [Title], [Price], [ConditionID], [Url], [Tier], [State], [Reason]
        FROM OPENJSON(@Rows) WITH (
            [ListingID]   VARCHAR (60)   '$.ListingID',
            [Site]        VARCHAR (20)   '$.Site',
            [Title]       NVARCHAR (200) '$.Title',
            [Price]       DECIMAL (9, 2) '$.Price',
            [ConditionID] INT            '$.ConditionID',
            [Url]         NVARCHAR (400) '$.Url',
            [Tier]        TINYINT        '$.Tier',
            [State]       TINYINT        '$.State',
            [Reason]      NVARCHAR (120) '$.Reason')
    ) AS s
    ON t.[ProductID] = @ProductID AND t.[ListingID] = s.[ListingID]
    WHEN MATCHED THEN
        UPDATE SET [Site] = s.[Site],
                   [Title] = s.[Title],
                   [Price] = s.[Price],
                   [ConditionID] = s.[ConditionID],
                   [Url] = s.[Url],
                   [Tier] = s.[Tier],
                   [State] = s.[State],
                   [Reason] = s.[Reason],
                   [LastSeen] = CASE WHEN @Seen = 1 THEN @Now ELSE t.[LastSeen] END,
                   [GoneAt] = CASE WHEN @Seen = 1 THEN NULL ELSE t.[GoneAt] END
    WHEN NOT MATCHED THEN
        INSERT ([ProductID], [ListingID], [Site], [Title], [Price], [ConditionID], [Url], [Tier], [State], [Reason], [FirstSeen], [LastSeen])
        VALUES (@ProductID, s.[ListingID], s.[Site], s.[Title], s.[Price], s.[ConditionID], s.[Url], s.[Tier], s.[State], s.[Reason], @Now, @Now);

    UPDATE l
    SET [GoneAt] = @Now
    FROM [dbo].[ProductListing] l
    INNER JOIN OPENJSON(@Gone) WITH ([ListingID] VARCHAR (60) '$') g ON g.[ListingID] = l.[ListingID]
    WHERE l.[ProductID] = @ProductID AND l.[GoneAt] IS NULL;

    DELETE FROM [dbo].[ProductListing]
    WHERE [ProductID] = @ProductID AND [Verdict] = 0 AND [LastSeen] < DATEADD(DAY, -120, @Now);

    COMMIT TRANSACTION;
END
