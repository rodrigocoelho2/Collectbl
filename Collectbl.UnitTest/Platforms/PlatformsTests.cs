using Collectbl.Library.Platforms;

namespace Collectbl.UnitTest.Platforms;

/// <summary>
/// The platform list: unique keys and IGDB ids, and the lookups.
/// </summary>
public sealed class PlatformsTests
{
    [Fact]
    public void Keys_AndIgdbIds_AreUnique()
    {
        Assert.Equal(Collectbl.Library.Platforms.Platforms.All.Count, Collectbl.Library.Platforms.Platforms.All.Select(static p => p.Key).Distinct().Count());
        var ids = Collectbl.Library.Platforms.Platforms.All.SelectMany(static p => p.IgdbIds).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Words_ArePlainLowerCase()
    {
        Assert.All(Collectbl.Library.Platforms.Platforms.All.SelectMany(static p => p.Words), static w => Assert.Matches("^[a-z0-9]+( [a-z0-9]+)*$", w));
        Assert.All(Collectbl.Library.Platforms.Platforms.All, static p => Assert.Matches("^#[0-9A-F]{6}$", p.Colour));
    }

    [Fact]
    public void Lookups()
    {
        Assert.Equal("gb", Collectbl.Library.Platforms.Platforms.FromIgdb(33)!.Key);
        Assert.Equal("snes", Collectbl.Library.Platforms.Platforms.FromIgdb(58)!.Key);
        Assert.Null(Collectbl.Library.Platforms.Platforms.FromIgdb(34));
        Assert.Equal(Collectbl.Library.Platforms.Platforms.OtherKey, Collectbl.Library.Platforms.Platforms.Get("nope").Key);
        Assert.True(Collectbl.Library.Platforms.Platforms.IsKnown("N64"));
    }
}
