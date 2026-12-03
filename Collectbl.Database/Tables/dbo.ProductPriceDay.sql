CREATE TABLE [dbo].[ProductPriceDay]
(
    [ProductID] INT            NOT NULL,
    [Day]       DATE           NOT NULL,
    [Loose]     DECIMAL (9, 2) NULL,
    [Complete]  DECIMAL (9, 2) NULL,
    [Sealed]    DECIMAL (9, 2) NULL,
    CONSTRAINT [PK_ProductPriceDay] PRIMARY KEY CLUSTERED ([ProductID] ASC, [Day] ASC),
    CONSTRAINT [FK_ProductPriceDay_Product] FOREIGN KEY ([ProductID]) REFERENCES [dbo].[Product] ([ProductID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'A product''s price guide as it was each day it was checked (the last check of the day wins): the price history on the item page.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'ProductPriceDay';
