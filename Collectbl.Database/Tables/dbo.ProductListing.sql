CREATE TABLE [dbo].[ProductListing]
(
    [ProductID]   INT             NOT NULL,
    [ListingID]   VARCHAR (60)    NOT NULL,
    [Site]        VARCHAR (20)    NOT NULL,
    [Title]       NVARCHAR (200)  NOT NULL,
    [Price]       DECIMAL (9, 2)  NOT NULL,
    [ConditionID] INT             NULL,
    [Url]         NVARCHAR (400)  NULL,
    [Tier]        TINYINT         NULL,
    [State]       TINYINT         NOT NULL,
    [Reason]      NVARCHAR (120)  NULL,
    [Verdict]     TINYINT         NOT NULL CONSTRAINT [DF_ProductListing_Verdict] DEFAULT (0),
    [FirstSeen]   DATETIME2 (3)   NOT NULL CONSTRAINT [DF_ProductListing_FirstSeen] DEFAULT (SYSUTCDATETIME()),
    [LastSeen]    DATETIME2 (3)   NOT NULL CONSTRAINT [DF_ProductListing_LastSeen] DEFAULT (SYSUTCDATETIME()),
    [GoneAt]      DATETIME2 (3)   NULL,
    CONSTRAINT [PK_ProductListing] PRIMARY KEY CLUSTERED ([ProductID] ASC, [ListingID] ASC),
    CONSTRAINT [FK_ProductListing_Product] FOREIGN KEY ([ProductID]) REFERENCES [dbo].[Product] ([ProductID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Every eBay listing the price guide looked at for a product, and what it did with it: State is ListingState (0 counted, 1 left out, 2 unsure: Check asks), Reason says why it was left out, Tier is PriceTier (NULL: none). Verdict is what someone in the house said (0 nothing, 1 it is mine, 2 it is not) and always wins, also for the same title listed again. GoneAt is when the listing was no longer for sale: counted ones that went are taken as probably sold, and weigh more than the asking prices for 90 days.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'ProductListing';
