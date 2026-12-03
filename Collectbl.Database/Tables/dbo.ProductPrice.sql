CREATE TABLE [dbo].[ProductPrice]
(
    [ProductID]     INT            NOT NULL,
    [Loose]         DECIMAL (9, 2) NULL,
    [LooseCount]    SMALLINT       NOT NULL CONSTRAINT [DF_ProductPrice_LooseCount] DEFAULT (0),
    [Complete]      DECIMAL (9, 2) NULL,
    [CompleteCount] SMALLINT       NOT NULL CONSTRAINT [DF_ProductPrice_CompleteCount] DEFAULT (0),
    [Sealed]        DECIMAL (9, 2) NULL,
    [SealedCount]   SMALLINT       NOT NULL CONSTRAINT [DF_ProductPrice_SealedCount] DEFAULT (0),
    [Currency]      CHAR (3)       NOT NULL CONSTRAINT [DF_ProductPrice_Currency] DEFAULT ('EUR'),
    [Marketplace]   VARCHAR (20)   NULL,
    [Query]         NVARCHAR (200) NULL,
    [Listings]      NVARCHAR (MAX) NULL,
    [CheckedAt]     DATETIME2 (3)  NOT NULL CONSTRAINT [DF_ProductPrice_CheckedAt] DEFAULT (SYSUTCDATETIME()),
    [PricedAt]      DATETIME2 (3)  NULL,
    [Problem]       NVARCHAR (300) NULL,
    CONSTRAINT [PK_ProductPrice] PRIMARY KEY CLUSTERED ([ProductID] ASC),
    CONSTRAINT [FK_ProductPrice_Product] FOREIGN KEY ([ProductID]) REFERENCES [dbo].[Product] ([ProductID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'The price guide of a product, from the listings on eBay (Browse API) in Marketplace (EBAY_ES…): the median asking price of the listings that matched, loose, complete in box and new/sealed, with how many listings each is from (Count). Query is what was searched; Listings is a JSON array of the listings used (title, price, tier, url), shown on the item page. CheckedAt is the last try; PricedAt the last time prices were found; Problem says why the last try failed (the prices before it stay).',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'ProductPrice';
