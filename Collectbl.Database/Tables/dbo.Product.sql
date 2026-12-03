CREATE TABLE [dbo].[Product]
(
    [ProductID]    INT             IDENTITY (1, 1) NOT NULL,
    [ProductKey]   VARCHAR (200)   NOT NULL,
    [Kind]         TINYINT         NOT NULL,
    [IgdbID]       INT             NULL,
    [Name]         NVARCHAR (300)  NOT NULL,
    [PlatformKey]  VARCHAR (20)    NOT NULL,
    [Region]       TINYINT         NOT NULL,
    [Variant]      NVARCHAR (80)   NULL,
    [CoverImageID] VARCHAR (64)    NULL,
    [ReleaseYear]  SMALLINT        NULL,
    [SearchQuery]  NVARCHAR (200)  NULL,
    [CreatedAt]    DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Product_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Product] PRIMARY KEY CLUSTERED ([ProductID] ASC),
    CONSTRAINT [UQ_Product_ProductKey] UNIQUE NONCLUSTERED ([ProductKey] ASC)
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'What can be owned and priced: one game on one platform in one region (a Game Boy Pokémon Yellow PAL), one console model (with its colour or edition in Variant), one accessory. Shared by every account, so two people with the same game share its price guide. ProductKey is built by the WebApi (g{IGDB id}-{platform}-{region}[-variant] for games from the catalog, c-… for consoles, m-… for things typed in by hand). Kind is ItemKind (1 game, 2 console, 3 accessory, 4 other), Region is Region (1 PAL, 2 NTSC-U, 3 NTSC-J, 4 other), PlatformKey one of Collectbl.Library.Platforms. CoverImageID is an IGDB image id. SearchQuery, when set, replaces the words the price guide searches for.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Product';
