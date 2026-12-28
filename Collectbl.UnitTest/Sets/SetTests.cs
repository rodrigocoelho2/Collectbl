using Collectbl.Library.Enums;
using Collectbl.Library.Sets;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Sets.Repositories;
using Collectbl.WebApi.Features.Sets.Services;

namespace Collectbl.UnitTest.Sets;

/// <summary>
/// The sets: which game of a set an owned one is, and what's missing.
/// </summary>
public sealed class SetTests
{
    [Fact]
    public void EveryEntryHasItsOwnKey_AndAKnownPlatform()
    {
        var entries = GameSets.All.SelectMany(static s => s.Entries).ToList();
        Assert.Equal(entries.Count, entries.Select(static e => e.Key).Distinct().Count());
        Assert.All(entries, static e => Assert.True(Collectbl.Library.Platforms.Platforms.IsKnown(e.PlatformKey)));
        Assert.All(entries, static e => Assert.True(e.Key.Length <= 120));
        Assert.All(GameSets.All, static s => Assert.All(s.Entries, e => Assert.Equal(e.Key, GameSets.Match(s, e.PlatformKey, e.Name)?.Key)));
    }

    [Theory]
    [InlineData("pokemon-ds", "ds", "Pokémon Black Version 2", "Black 2")]
    [InlineData("pokemon-ds", "ds", "Pokémon Black", "Black")]
    [InlineData("pokemon-ds", "ds", "Pokémon Diamond", "Diamond")]
    [InlineData("pokemon-ds", "ds", "Pokémon Mystery Dungeon: Blue Rescue Team", null)]
    [InlineData("pokemon-switch", "switch", "Pokémon Brilliant Diamond", "Brilliant Diamond")]
    [InlineData("pokemon-gb", "gb", "Pokémon Yellow Version: Special Pikachu Edition", "Yellow")]
    [InlineData("pokemon-gb", "gbc", "Pokémon Yellow Version", null)]
    [InlineData("ff-ps1", "ps1", "Final Fantasy 7", "VII")]
    [InlineData("crash-ps1", "ps1", "Crash Bandicoot: Warped", "Crash 3")]
    [InlineData("crash-ps1", "ps1", "Crash Bandicoot", "Crash")]
    [InlineData("metroid-gc", "gc", "Metroid Prime 2: Echoes", "Echoes")]
    [InlineData("metroid-gc", "gc", "Metroid Prime", "Prime")]
    [InlineData("zelda-gc", "wii", "The Legend of Zelda: Twilight Princess", "Twilight Wii")]
    [InlineData("spyro-ps1", "ps1", "Spyro: Year of the Dragon", "Year of the Dragon")]
    public void Match_PicksTheRightGame(string set, string platform, string name, string? expected) =>
        Assert.Equal(expected, GameSets.Match(GameSets.All.Single(s => s.Key == set), platform, name)?.Short);

    [Fact]
    public void Build_SaysWhatsMissing_AndWhatItCosts()
    {
        List<ItemDTO> items =
        [
            new() { Id = 1, Kind = ItemKind.Game, Status = ItemStatus.Owned, Name = "Pokémon Emerald Version", PlatformKey = "gba", Value = 95m, Completeness = Completeness.Loose },
            new() { Id = 2, Kind = ItemKind.Game, Status = ItemStatus.Wishlist, Name = "Pokémon Ruby Version", PlatformKey = "gba", Loose = 40m, Complete = 120m, Completeness = Completeness.Complete },
        ];
        List<SetProductRow> products = [new() { EntryKey = "gba-pokemon-sapphire-version", ProductID = 5, Loose = 45m, CheckedAt = DateTime.UtcNow, Name = "Pokémon Sapphire Version" }];

        var set = Assert.Single(SetRules.Build(items, products));

        Assert.Equal("pokemon-gba", set.Key);
        Assert.Equal(1, set.Have);
        Assert.Equal(PriceTier.Loose, set.Tier);
        Assert.Equal(85m, set.ToFinish);
        Assert.Equal(2, set.Unpriced);
        Assert.True(set.Games.Single(static g => g.Short == "Ruby").Wishlisted);
        Assert.Equal(["gba-pokemon-firered-version", "gba-pokemon-leafgreen-version"], SetRules.Due([set], products, DateTime.UtcNow, 7).Select(static d => d.Entry.Key));
    }
}
