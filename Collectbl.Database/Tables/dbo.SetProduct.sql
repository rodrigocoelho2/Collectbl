CREATE TABLE [dbo].[SetProduct]
(
    [EntryKey]  VARCHAR (120) NOT NULL,
    [ProductID] INT           NOT NULL,
    CONSTRAINT [PK_SetProduct] PRIMARY KEY CLUSTERED ([EntryKey] ASC),
    CONSTRAINT [FK_SetProduct_Product] FOREIGN KEY ([ProductID]) REFERENCES [dbo].[Product] ([ProductID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'The product that prices a game of a set (Collectbl.Library.Sets.GameSets) nobody here has yet, by the entry''s key.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SetProduct';
