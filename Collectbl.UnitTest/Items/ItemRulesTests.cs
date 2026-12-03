using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.WebApi.Features.Items.Models.Entities;
using Collectbl.WebApi.Features.Items.Services;

namespace Collectbl.UnitTest.Items;

/// <summary>
/// What a copy is worth, how its price moved, which product it is, and the home page's numbers.
/// </summary>
public sealed class ItemRulesTests
{
    private static ItemRow Row(bool item = true, bool box = false, bool manual = false, bool sealedCopy = false) => new()
    {
        ItemID = 1,
        Name = "Pokémon Yellow",
        PlatformKey = "gb",
        Kind = (byte)ItemKind.Game,
        Status = (byte)ItemStatus.Owned,
        Region = (byte)Region.Pal,
        HasItem = item,
        HasBox = box,
        HasManual = manual,
        IsSealed = sealedCopy,
        Loose = 30m,
        Complete = 100m,
        Sealed = 600m,
    };

    [Theory]
    [InlineData(true, false, false, false, Completeness.Loose)]
    [InlineData(true, true, false, false, Completeness.Boxed)]
    [InlineData(true, true, true, false, Completeness.Complete)]
    [InlineData(false, false, false, true, Completeness.Sealed)]
    [InlineData(false, true, true, false, Completeness.PartsOnly)]
    [InlineData(false, false, false, false, Completeness.Unknown)]
    [InlineData(true, false, true, false, Completeness.Loose)]
    public void Completeness_FollowsTheParts(bool item, bool box, bool manual, bool sealedCopy, Completeness expected) =>
        Assert.Equal(expected, Copies.Of(item, box, manual, sealedCopy));

    [Theory]
    [InlineData(true, false, false, false, 30)]
    [InlineData(true, true, false, false, 65)]
    [InlineData(true, true, true, false, 100)]
    [InlineData(true, true, true, true, 600)]
    public void Value_FromTheGuide(bool item, bool box, bool manual, bool sealedCopy, int expected)
    {
        var (value, source) = ItemRules.Value(Row(item, box, manual, sealedCopy));
        Assert.Equal(expected, value);
        Assert.Equal(ValueSource.Guide, source);
    }

    [Fact]
    public void Value_YourOwnValueWins()
    {
        var row = Row();
        row.ManualValue = 45m;
        Assert.Equal((45m, ValueSource.Manual), ItemRules.Value(row));
    }

    [Fact]
    public void Value_NoGuideNoValue()
    {
        var row = Row(box: true, manual: true);
        row.Complete = null;
        Assert.Equal(((decimal?)null, ValueSource.None), ItemRules.Value(row));
    }

    [Fact]
    public void Trend_ComparesTheTierOfTheCopy()
    {
        var row = Row(box: true, manual: true);
        row.CompleteThen = 80m;
        Assert.Equal(25m, ItemRules.Trend(row));
        row.CompleteThen = null;
        Assert.Null(ItemRules.Trend(row));
    }

    [Fact]
    public void ProductKey_OneGameOnOnePlatformInOneRegion()
    {
        Assert.Equal("g1234-gb-1", ItemRules.ProductKey(ItemKind.Game, 1234, "Pokémon Yellow", "gb", Region.Pal, null));
        Assert.Equal("g1234-gb-2", ItemRules.ProductKey(ItemKind.Game, 1234, "Pokémon Yellow", "gb", Region.NtscU, " "));
        Assert.Equal("c-gbc-1-atomic-purple", ItemRules.ProductKey(ItemKind.Console, null, "Game Boy Color", "gbc", Region.Pal, "Atomic Purple"));
        Assert.Equal("m3-gb-1-link-cable", ItemRules.ProductKey(ItemKind.Accessory, null, "Link Cable!", "gb", Region.Pal, null));
        Assert.Equal("m1-snes-1-chrono-trigger", ItemRules.ProductKey(ItemKind.Game, null, "Chrono Trigger", "snes", Region.Pal, null));
    }

    [Fact]
    public void Home_CountsOwnedThingsOnly()
    {
        var owned = ItemRules.ToDTO(Row(box: true, manual: true));
        owned.PaidPrice = 40m;
        var console = ItemRules.ToDTO(new ItemRow { ItemID = 2, Name = "Game Boy Color", PlatformKey = "gbc", Kind = (byte)ItemKind.Console, Status = (byte)ItemStatus.Owned, Region = 1, HasItem = true, Loose = 85m });
        var wanted = ItemRules.ToDTO(new ItemRow { ItemID = 3, Name = "Pokémon Crystal", PlatformKey = "gbc", Kind = (byte)ItemKind.Game, Status = (byte)ItemStatus.Wishlist, Region = 1, HasItem = true, Loose = 60m, TargetPrice = 70m });

        var home = ItemRules.Home([owned, console, wanted]);

        Assert.Equal(185m, home.Value);
        Assert.Equal(40m, home.Paid);
        Assert.Equal(60m, home.Gain);
        Assert.Equal(40m, home.GainBase);
        Assert.Equal(2, home.Items);
        Assert.Equal(1, home.Games);
        Assert.Equal(1, home.Consoles);
        Assert.Equal(1, home.CompleteGames);
        Assert.Equal(1, home.Wishlist);
        Assert.Equal(1, home.WishlistUnderTarget);
        Assert.Equal("gb", home.Platforms[0].Key);
        Assert.Equal(2, home.Top.Count);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(99999, true)]
    [InlineData(-1, false)]
    [InlineData(100000, false)]
    public void IsPrice_AcceptsEmptyAndSensiblePrices(int? price, bool expected) => Assert.Equal(expected, ItemRules.IsPrice(price));
}
