using Collectbl.Library.Enums;
using Collectbl.Sdk.Models;
using Collectbl.Website.Helpers;

namespace Collectbl.UnitTest.Website;

/// <summary>
/// Collection → Check the values: what makes a value worth a second look.
/// </summary>
public sealed class ValueCheckTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Row_AWellPricedGameHasNoFlags()
    {
        var row = ValueCheck.Row(Game(40m, 12), 1, 40m, Now);

        Assert.Empty(row.Flags);
        Assert.Equal(ValueLevel.None, row.Severity);
        Assert.Equal(12, row.Listings);
    }

    [Fact]
    public void Row_FewListingsIsWorthALook()
    {
        var row = ValueCheck.Row(Game(40m, 2), 1, 40m, Now);

        Assert.Equal(ValueLevel.Warn, row.Severity);
        Assert.Contains(row.Flags, static f => f.Text == "Only 2 listings");
    }

    [Fact]
    public void Row_NoPriceIsWrong()
    {
        var row = ValueCheck.Row(Game(null, 0), 1, 0m, Now);

        Assert.Equal(ValueLevel.Bad, row.Severity);
    }

    [Fact]
    public void Row_FarAboveItsPlatform()
    {
        var row = ValueCheck.Row(Game(453m, 10), 5, 30m, Now);

        Assert.Contains(row.Flags, static f => f.Text.StartsWith("15× the usual", StringComparison.Ordinal));
    }

    [Fact]
    public void Row_FarFromWhatWasPaid()
    {
        var item = Game(831m, 10);
        item.PaidPrice = 150m;

        var row = ValueCheck.Row(item, 1, 831m, Now);

        Assert.Contains(row.Flags, static f => f.Text.StartsWith("Far from", StringComparison.Ordinal));
    }

    [Fact]
    public void Row_YourOwnValueIsNotWorthALook()
    {
        var item = Game(453m, 0);
        item.ValueSource = ValueSource.Manual;

        var row = ValueCheck.Row(item, 5, 30m, Now);

        Assert.Equal(ValueLevel.Info, row.Severity);
    }

    [Fact]
    public void Rows_TheFlaggedOnesFirstAndSoldOnesLeftOut()
    {
        var fine = Game(40m, 12);
        fine.Id = 1;
        var few = Game(20m, 1);
        few.Id = 2;
        var sold = Game(10m, 1);
        sold.Id = 3;
        sold.Status = ItemStatus.Sold;

        var rows = ValueCheck.Rows([fine, few, sold], Now);

        Assert.Equal([2L, 1L], rows.Select(static r => r.Item.Id));
        Assert.Contains("Only 1 listing", ValueCheck.AsText(rows));
    }

    private static ItemDTO Game(decimal? value, int listings) => new()
    {
        Kind = ItemKind.Game,
        Status = ItemStatus.Owned,
        Name = "A game",
        PlatformKey = "pc",
        HasItem = true,
        Completeness = Completeness.Loose,
        Value = value,
        Loose = value,
        LooseCount = listings,
        ValueSource = ValueSource.Guide,
        CheckedAt = Now.AddHours(-2),
    };
}
