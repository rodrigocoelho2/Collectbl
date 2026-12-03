using Collectbl.WebApi.Features.Catalog;
using Collectbl.WebApi.Features.Catalog.Services;
using Collectbl.WebApi.Features.Jobs;

namespace Collectbl.UnitTest.Catalog;

/// <summary>
/// IGDB's games as the catalog keeps them, and a game's name out of a barcode's listing.
/// </summary>
public sealed class CatalogTests
{
    [Fact]
    public void Map_KeepsTheKnownPlatformsInListOrder()
    {
        var game = IgdbCatalog.Map(new IgdbGame
        {
            Id = 1,
            Name = " Pokémon Yellow ",
            FirstReleaseDate = 906_336_000,   // 21 Sep 1998
            Cover = new IgdbImage { ImageId = "co1abc" },
            Platforms = [22, 33, 34, 33],
        });

        Assert.Equal("Pokémon Yellow", game.Name);
        Assert.Equal(1998, game.Year);
        Assert.Equal("co1abc", game.CoverImageId);
        Assert.Equal(["gb", "gbc"], game.Platforms);
    }

    [Theory]
    [InlineData("Pokemon Amarillo Game Boy PAL ESP Nintendo [Completo]", "pokemon amarillo")]
    [InlineData("The Legend of Zelda Ocarina of Time - N64 - PAL (boxed)", "the legend of zelda ocarina of")]
    public void QueryFromTitle_DropsPlatformRegionAndCondition(string title, string expected) =>
        Assert.Equal(expected, CatalogService.QueryFromTitle(title));

    [Theory]
    [InlineData("2026-12-03T04:59", "2026-12-02", false)]
    [InlineData("2026-12-03T05:00", "2026-12-02", true)]
    [InlineData("2026-12-03T23:00", "2026-12-03", false)]
    public void Jobs_RunOnceADayFromFive(string now, string lastRun, bool expected) =>
        Assert.Equal(expected, CollectblJobs.IsDue(DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture), DateOnly.Parse(lastRun, System.Globalization.CultureInfo.InvariantCulture)));
}
