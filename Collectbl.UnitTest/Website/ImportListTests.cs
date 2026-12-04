using Collectbl.Library.Enums;
using Collectbl.Sdk.Models;
using Collectbl.Website.Controllers;
using Collectbl.Website.Helpers;

namespace Collectbl.UnitTest.Website;

/// <summary>
/// Add → Import list: reading the lines, finding the platform, and picking the catalog's game.
/// </summary>
public sealed class ImportListTests
{
    [Fact]
    public void Parse_AGameWithEverything()
    {
        var line = Assert.Single(ImportList.Parse("game | Pokémon Crystal | gbc | pal | cartridge | mint | 90 | 2026-10 |  | from a collector"));

        Assert.True(line.IsValid, string.Join(" ", line.Errors));
        var r = line.Request;
        Assert.Equal(ItemKind.Game, r.Kind);
        Assert.Equal(ItemStatus.Owned, r.Status);
        Assert.Equal("Pokémon Crystal", r.Name);
        Assert.Equal("gbc", r.PlatformKey);
        Assert.Equal(Region.Pal, r.Region);
        Assert.True(r.HasItem);
        Assert.False(r.HasBox);
        Assert.False(r.HasManual);
        Assert.Equal(ItemCondition.Mint, r.Condition);
        Assert.Equal(90m, r.PaidPrice);
        Assert.Equal(new DateOnly(2026, 10, 1), r.PaidOn);
        Assert.Null(r.Variant);
        Assert.Equal("from a collector", r.Notes);
    }

    [Fact]
    public void Parse_OnlyTheNeededColumns()
    {
        var line = Assert.Single(ImportList.Parse("game | Pokémon Stadium | n64"));

        Assert.True(line.IsValid);
        Assert.Equal("n64", line.Request.PlatformKey);
        Assert.Equal(Region.Pal, line.Request.Region);
        Assert.True(line.Request.HasItem);
        Assert.Null(line.Request.Condition);
        Assert.Null(line.Request.PaidPrice);
    }

    [Fact]
    public void Parse_AConsoleWithItsBoxFromJapan()
    {
        var line = Assert.Single(ImportList.Parse("console | Nintendo 64 | n64 | ntsc-j | console + box | mint |  |  | Japanese"));

        Assert.True(line.IsValid, string.Join(" ", line.Errors));
        Assert.Equal(ItemKind.Console, line.Request.Kind);
        Assert.Equal(Region.NtscJ, line.Request.Region);
        Assert.True(line.Request.HasItem);
        Assert.True(line.Request.HasBox);
        Assert.Equal("Japanese", line.Request.Variant);
    }

    [Fact]
    public void Parse_AConsoleWithoutAName_TakesThePlatforms()
    {
        var line = Assert.Single(ImportList.Parse("console |  | ps5"));

        Assert.True(line.IsValid, string.Join(" ", line.Errors));
        Assert.Equal("PlayStation 5", line.Request.Name);
    }

    [Fact]
    public void Parse_Wishlist_PaidIsTheAlertPrice()
    {
        var line = Assert.Single(ImportList.Parse("wishlist game | Pokémon Snap | n64 | pal | complete |  | 40"));

        Assert.True(line.IsValid);
        Assert.Equal(ItemStatus.Wishlist, line.Request.Status);
        Assert.Equal(40m, line.Request.TargetPrice);
        Assert.Null(line.Request.PaidPrice);
        Assert.True(line.Request.HasBox);
        Assert.True(line.Request.HasManual);
    }

    [Theory]
    [InlineData("sealed", true, true, true, true)]
    [InlineData("complete", true, true, true, false)]
    [InlineData("cib", true, true, true, false)]
    [InlineData("cartridge box", true, true, false, false)]
    [InlineData("disc + manual", true, false, true, false)]
    [InlineData("loose", true, false, false, false)]
    [InlineData("", true, false, false, false)]
    public void Parse_WhatsThere(string has, bool item, bool box, bool manual, bool isSealed)
    {
        var line = Assert.Single(ImportList.Parse($"game | Pokémon Red | gb | pal | {has}"));

        Assert.True(line.IsValid, string.Join(" ", line.Errors));
        Assert.Equal(item, line.Request.HasItem);
        Assert.Equal(box, line.Request.HasBox);
        Assert.Equal(manual, line.Request.HasManual);
        Assert.Equal(isSealed, line.Request.IsSealed);
    }

    [Fact]
    public void Parse_SkipsCommentsAndEmptyLines_AndKeepsLineNumbers()
    {
        var lines = ImportList.Parse("# my shelf\n\ngame | Pokémon Red | gb\r\ngame | Pokémon Blue | gb");

        Assert.Equal(2, lines.Count);
        Assert.Equal(3, lines[0].Number);
        Assert.Equal(4, lines[1].Number);
    }

    [Theory]
    [InlineData("tamagotchi | Pokémon Red | gb", "isn't a type")]
    [InlineData("game |  | gb", "No name")]
    [InlineData("game | Pokémon Red | gameboy pocket color", "isn't a platform")]
    [InlineData("game | Pokémon Red | gb | mars", "isn't a region")]
    [InlineData("game | Pokémon Red | gb | pal | shiny", "say what's there")]
    [InlineData("game | Pokémon Red | gb | pal | | pristine", "isn't a condition")]
    [InlineData("game | Pokémon Red | gb | pal | | | lots", "isn't a price")]
    [InlineData("game | Pokémon Red | gb | pal | | | 42 | last year", "isn't a date")]
    public void Parse_SaysWhatsWrong(string text, string problem)
    {
        var line = Assert.Single(ImportList.Parse(text));

        Assert.False(line.IsValid);
        Assert.Contains(line.Errors, e => e.Contains(problem, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("gbc", "gbc")]
    [InlineData("Game Boy Color", "gbc")]
    [InlineData("GBA SP", "gba")]
    [InlineData("DSi XL", "ds")]
    [InlineData("2DS XL", "3ds")]
    [InlineData("New 2DS XL", "3ds")]
    [InlineData("PSP 3000", "psp")]
    [InlineData("PS Vita", "vita")]
    [InlineData("Nintendo 64", "n64")]
    [InlineData("Switch", "switch")]
    [InlineData("PlayStation 2", "ps2")]
    [InlineData("Wii", "wii")]
    public void FindPlatform_ByKeyNameOrModel(string text, string key) => Assert.Equal(key, ImportList.FindPlatform(text));

    [Fact]
    public void BestMatch_PrefersTheSameWords_OverTheCatalogsOrder()
    {
        List<CatalogGameDTO> found =
        [
            new() { Id = 1, Name = "Pokémon Red and Green" },
            new() { Id = 2, Name = "Pokémon Red Version" },
            new() { Id = 3, Name = "Pokémon Mystery Dungeon: Red Rescue Team" },
        ];

        Assert.Equal(1, ImportList.BestMatch("Pokémon Red", found));
    }

    [Theory]
    [InlineData("Pokémon Black 2", "Pokémon Black Version 2", 100)]
    [InlineData("Pokémon: Let's Go, Pikachu!", "Pokémon: Let's Go, Pikachu!", 100)]
    [InlineData("Pokémon Yellow", "Pokémon Yellow Version: Special Pikachu Edition", 70)]
    [InlineData("Pokémon Snap", "New Pokémon Snap", 80)]
    [InlineData("Pokémon Red", "Pokémon Blue Version", 0)]
    public void Score_CountsTheWords(string typed, string candidate, int score) => Assert.Equal(score, ImportList.Score(typed, candidate));

    [Fact]
    public void PickValue_GoesBothWays()
    {
        var game = new CatalogGameDTO { Id = 1511, Name = "Pokémon Crystal Version ~ JP", Year = 2000, CoverImageId = "co1x2y" };

        var pick = AddController.ReadPick(AddController.PickValue(game));

        Assert.True(pick.HasValue);
        var (id, year, cover, name) = pick.GetValueOrDefault();
        Assert.Equal(1511, id);
        Assert.Equal(2000, year);
        Assert.Equal("co1x2y", cover);
        Assert.Equal("Pokémon Crystal Version ~ JP", name);
        Assert.Null(AddController.ReadPick(string.Empty));
    }

    [Theory]
    [InlineData("Metroid Prime 4: Beyond - Nintendo Switch 2 Edition", "Metroid Prime 4: Beyond")]
    [InlineData("Overwatch: Origins Edition", "Overwatch")]
    [InlineData("Grand Theft Auto V: Premium Edition", "Grand Theft Auto V")]
    [InlineData("Ratchet & Clank: QForce", "Ratchet & Clank: QForce")]
    [InlineData("Pokémon Sword", "Pokémon Sword")]
    public void Core_LeavesOutDashesAndEditions(string name, string core) => Assert.Equal(core, ImportList.Core(name));

    [Fact]
    public void SimplerQueries_CoreThenBeforeTheColon()
    {
        Assert.Equal(["Metroid Prime 4: Beyond", "Metroid Prime 4"], ImportList.SimplerQueries("Metroid Prime 4: Beyond - Nintendo Switch 2 Edition"));
        Assert.Equal(["Ratchet & Clank"], ImportList.SimplerQueries("Ratchet & Clank: QForce"));
        Assert.Equal(["Overwatch"], ImportList.SimplerQueries("Overwatch: Origins Edition"));
        Assert.Empty(ImportList.SimplerQueries("Up"));
    }

    [Fact]
    public void Match_AnEditionsName_IsSureOfTheGameWithoutIt()
    {
        List<CatalogGameDTO> found = [new() { Id = 1, Name = "Metroid Prime 4: Beyond" }, new() { Id = 2, Name = "Metroid Prime Trilogy" }];

        var (index, sure) = ImportList.Match("Metroid Prime 4: Beyond - Nintendo Switch 2 Edition", found);

        Assert.Equal(0, index);
        Assert.True(sure);
    }

    [Fact]
    public void Match_ATitleFromAnotherCountry_PicksNothing()
    {
        List<CatalogGameDTO> found = [new() { Id = 1, Name = "Ratchet & Clank: Full Frontal Assault" }, new() { Id = 2, Name = "Ratchet & Clank: Into the Nexus" }];

        Assert.Equal((-1, false), ImportList.Match("Ratchet & Clank: QForce", found));
    }
}
