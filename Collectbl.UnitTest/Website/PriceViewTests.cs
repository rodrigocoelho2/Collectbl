using Collectbl.Library.Enums;
using Collectbl.Sdk.Models;
using Collectbl.Website.Helpers;
using Collectbl.Website.Model;

namespace Collectbl.UnitTest.Website;

/// <summary>
/// The price strip, what a missing box would add, and the list a photo becomes.
/// </summary>
public sealed class PriceViewTests
{
    private static ListingDTO L(decimal price, ListingState state = ListingState.Counted, string? reason = null, ListingVerdict verdict = ListingVerdict.None, PriceTier? tier = PriceTier.Loose, DateOnly? gone = null) =>
        new() { Id = "v1|" + price + state + verdict, Title = "x", Price = price, Tier = tier, State = state, Reason = reason, Verdict = verdict, GoneOn = gone };

    private static ItemDTO Emerald() => new()
    {
        Id = 7, Kind = ItemKind.Game, Name = "Pokémon Emerald Version", PlatformKey = "gba", HasItem = true, Completeness = Completeness.Loose,
        Loose = 110m, LooseCount = 4, Complete = 320m, CompleteCount = 9, Value = 110m, ValueSource = ValueSource.Guide,
    };

    [Fact]
    public void Of_DrawsTheListingsThatAreAboutTheCopy_AndGroupsTheRest()
    {
        var view = PriceView.Of(new ItemDetailDTO
        {
            Item = Emerald(),
            Listings =
            [
                L(100m), L(108m, gone: new DateOnly(2026, 12, 3)), L(112m), L(120m), L(320m, tier: PriceTier.Complete),
                L(300m, ListingState.Unsure, "Much dearer than the others"), L(105m, verdict: ListingVerdict.NotMine),
                L(9m, ListingState.LeftOut, "A copy, not an original", tier: null), L(12m, ListingState.LeftOut, "A copy, not an original", tier: null),
            ],
        });

        Assert.Equal(6, view.Dots.Count);
        Assert.Equal(4, view.Dots.Count(static d => d.Counts));
        Assert.Equal(1, view.Sold);
        Assert.Equal(PriceTrust.Fair, view.Trust);
        Assert.Equal(100m, view.Low);
        Assert.Equal(120m, view.High);
        Assert.Equal(98m, view.Dots[^1].X);
        Assert.Equal(50m, view.Middle);
        var left = Assert.Single(view.LeftOut);
        Assert.Equal(2, left.Listings.Count);
        Assert.Equal("Find its box and manual and it's worth about €320: €210 more.", view.Finish);
    }

    [Fact]
    public void Of_WithManyListings_DrawsASampleWithBothEnds()
    {
        var view = PriceView.Of(new ItemDetailDTO { Item = Emerald(), Listings = [.. Enumerable.Range(1, 150).Select(static n => L(n))] });
        Assert.Equal(PriceView.MaxDots, view.Dots.Count);
        Assert.Equal(1m, view.Low);
        Assert.Equal(150m, view.High);
    }

    [Fact]
    public void Of_WithoutListings_DrawsNothing()
    {
        var view = PriceView.Of(new ItemDetailDTO { Item = new ItemDTO { Kind = ItemKind.Console, PlatformKey = "gc" } });
        Assert.Empty(view.Dots);
        Assert.Null(view.Middle);
        Assert.Null(view.Finish);
        Assert.Equal(PriceTrust.None, view.Trust);
    }

    [Fact]
    public void FromPhoto_IsAListTheImportReads()
    {
        var text = ImportList.FromPhoto(
        [
            new ShelfGameDTO { Title = "Pokémon Emerald | Version", PlatformKey = "gba", Kind = ItemKind.Game },
            new ShelfGameDTO { Title = "Final Fantasy VII", PlatformKey = "ps1", Kind = ItemKind.Game, HasBox = true },
            new ShelfGameDTO { Title = "Nintendo 64", PlatformKey = "n64", Kind = ItemKind.Console },
        ]);
        var lines = ImportList.Parse(text);
        Assert.Equal(3, lines.Count);
        Assert.All(lines, static l => Assert.True(l.IsValid));
        Assert.False(lines[0].Request.HasBox);
        Assert.True(lines[1].Request.HasManual);
        Assert.Equal(ItemKind.Console, lines[2].Request.Kind);
        Assert.True(ImportList.Has([Emerald()], new ItemSaveRequest { Kind = ItemKind.Game, PlatformKey = "gba", Name = "Pokemon Emerald" }, new CatalogGameDTO { Name = "Pokémon Emerald Version" }));
        Assert.False(ImportList.Has([Emerald()], new ItemSaveRequest { Kind = ItemKind.Game, PlatformKey = "gb", Name = "Pokémon Emerald Version" }, null));
    }

    [Theory]
    [InlineData("Pokémon Emerald Version", "Emerald")]
    [InlineData("The Legend of Zelda: Majora's Mask", "Majora's Mask")]
    [InlineData("Super Mario 64", "Super Mario 64")]
    [InlineData("Pokémon Yellow Version: Special Pikachu Edition", "Yellow")]
    public void Spine_IsShort(string name, string expected) =>
        Assert.Equal(expected, Fmt.Spine(new ItemDTO { Kind = ItemKind.Game, Name = name, PlatformKey = "gba" }));
}
