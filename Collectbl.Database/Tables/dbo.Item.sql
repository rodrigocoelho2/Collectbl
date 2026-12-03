CREATE TABLE [dbo].[Item]
(
    [ItemID]      BIGINT          IDENTITY (1, 1) NOT NULL,
    [UserID]      BIGINT          NOT NULL,
    [ProductID]   INT             NOT NULL,
    [Status]      TINYINT         NOT NULL,
    [HasItem]     BIT             NOT NULL CONSTRAINT [DF_Item_HasItem] DEFAULT (1),
    [HasBox]      BIT             NOT NULL CONSTRAINT [DF_Item_HasBox] DEFAULT (0),
    [HasManual]   BIT             NOT NULL CONSTRAINT [DF_Item_HasManual] DEFAULT (0),
    [HasExtras]   BIT             NOT NULL CONSTRAINT [DF_Item_HasExtras] DEFAULT (0),
    [IsSealed]    BIT             NOT NULL CONSTRAINT [DF_Item_IsSealed] DEFAULT (0),
    [Condition]   TINYINT         NULL,
    [PaidPrice]   DECIMAL (9, 2)  NULL,
    [PaidOn]      DATE            NULL,
    [BoughtFrom]  NVARCHAR (80)   NULL,
    [Location]    NVARCHAR (80)   NULL,
    [Notes]       NVARCHAR (1000) NULL,
    [ManualValue] DECIMAL (9, 2)  NULL,
    [TargetPrice] DECIMAL (9, 2)  NULL,
    [AddedAt]     DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Item_AddedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]   DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Item_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Item] PRIMARY KEY CLUSTERED ([ItemID] ASC),
    CONSTRAINT [FK_Item_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE,
    CONSTRAINT [FK_Item_Product] FOREIGN KEY ([ProductID]) REFERENCES [dbo].[Product] ([ProductID])
);
GO

CREATE NONCLUSTERED INDEX [IX_Item_UserID]
    ON [dbo].[Item] ([UserID] ASC, [Status] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_Item_ProductID]
    ON [dbo].[Item] ([ProductID] ASC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'One copy on someone''s shelf, or on their wishlist. Status is ItemStatus (1 owned, 2 wishlist, 3 sold). What it has: HasItem (the cartridge, disc or console), HasBox, HasManual, HasExtras (inserts, poster, map), IsSealed (new); how complete it is follows from these (Collectbl.Library.Items.Copies). Condition is ItemCondition (1 mint … 5 poor; NULL = not said). PaidPrice / PaidOn / BoughtFrom are what the person paid, when and where; Location is where it sits (Shelf A, row 2). ManualValue, when set, is the value the person gives it and wins over the price guide. TargetPrice is the price the person would buy a wishlisted thing at. Two copies of the same game are two rows.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Item';
