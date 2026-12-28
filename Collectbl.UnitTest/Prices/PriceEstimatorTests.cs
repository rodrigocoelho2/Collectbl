using Collectbl.Library.Enums;
using Collectbl.WebApi.Features.Prices.Services;

namespace Collectbl.UnitTest.Prices;

/// <summary>
/// The price guide: which listings count, which price each counts for, and the medians without the outliers.
/// </summary>
public sealed class PriceEstimatorTests
{
    private static readonly PricedProduct Yellow = new(ItemKind.Game, "gb", Region.Pal, "Pokémon Yellow Version: Special Pikachu Edition", null, "pokemon yellow");
    private static readonly PricedProduct Ocarina = new(ItemKind.Game, "n64", Region.Pal, "The Legend of Zelda: Ocarina of Time", null, "legend zelda");
    private static readonly PricedProduct GameBoyColor = new(ItemKind.Console, "gbc", Region.Pal, "Game Boy Color", null, "Game Boy Color");

    private static int _id;

    private static Listing L(string title, decimal price, int? condition = 3000, string currency = "EUR") =>
        new((++_id).ToString(System.Globalization.CultureInfo.InvariantCulture), title, price, currency, condition, "https://www.ebay.es/itm/" + _id);

    [Theory]
    [InlineData("Pokemon Yellow Game Boy PAL", true)]
    [InlineData("Pokemon Yellow GB", true)]
    [InlineData("Pokemon Yellow Repro Game Boy", false)]
    [InlineData("Lote juegos Game Boy Pokemon Yellow Red Blue", false)]
    [InlineData("Pokemon Yellow Game Boy Advance", false)]
    [InlineData("Pokemon Yellow Game Boy NTSC USA", false)]
    [InlineData("Consola Game Boy con Pokemon Yellow", false)]
    [InlineData("Pokemon Yellow Solo Caja Game Boy", false)]
    public void Fits_OnlyThatGame(string title, bool expected) =>
        Assert.Equal(expected, PriceEstimator.Fits(Yellow, ListingText.Normalize(title)));

    [Fact]
    public void Fits_NotASequelTheNameDoesntHave()
    {
        var land = new PricedProduct(ItemKind.Game, "gb", Region.Pal, "Super Mario Land", null, "super mario land");
        Assert.True(PriceEstimator.Fits(land, ListingText.Normalize("Super Mario Land Game Boy PAL")));
        Assert.False(PriceEstimator.Fits(land, ListingText.Normalize("Super Mario Land 2 6 Golden Coins Game Boy")));
        var ps2 = new PricedProduct(ItemKind.Game, "ps2", Region.Pal, "Final Fantasy X", null, "final fantasy x");
        Assert.True(PriceEstimator.Fits(ps2, ListingText.Normalize("Final Fantasy X PlayStation 2 PAL")));
    }

    [Theory]
    [InlineData("Pokemon Yellow Game Boy PAL", "cartridge", PriceTier.Loose)]
    [InlineData("Pokemon Yellow Game Boy solo cartucho", "cartridge", PriceTier.Loose)]
    [InlineData("Pokemon Yellow Game Boy CIB", "cartridge", PriceTier.Complete)]
    [InlineData("Pokemon Amarillo completo caja y manual", "cartridge", PriceTier.Complete)]
    [InlineData("Pokemon Gelbe Edition OVP mit Anleitung", "cartridge", PriceTier.Complete)]
    [InlineData("Pokemon Yellow precintado", "cartridge", PriceTier.Sealed)]
    [InlineData("Final Fantasy X PS2", "disc", PriceTier.Complete)]
    [InlineData("Final Fantasy X PS2 disc only", "disc", PriceTier.Loose)]
    public void TierOf_ReadsTheTitle(string title, string media, PriceTier expected) =>
        Assert.Equal(expected, PriceEstimator.TierOf(ItemKind.Game, media, ListingText.Normalize(title), 3000));

    [Theory]
    [InlineData("Pokemon Yellow boxed")]
    [InlineData("Pokemon Yellow con caja sin manual")]
    public void TierOf_ABoxWithoutTheManualDoesntCount(string title) =>
        Assert.Null(PriceEstimator.TierOf(ItemKind.Game, "cartridge", ListingText.Normalize(title), 3000));

    [Fact]
    public void Estimate_TakesTheMedianOfEachTier()
    {
        var estimate = PriceEstimator.Estimate(Yellow,
        [
            L("Pokemon Yellow Game Boy", 28m), L("Pokemon Yellow GB PAL", 32m), L("Pokemon Yellow Gameboy", 30m),
            L("Pokemon Yellow Game Boy CIB", 95m), L("Pokemon Yellow complete in box GB", 105m),
            L("Pokemon Yellow Game Boy sealed", 600m),
        ]);

        Assert.Equal(30m, estimate.Loose);
        Assert.Equal(3, estimate.LooseCount);
        Assert.Equal(100m, estimate.Complete);
        Assert.Equal(2, estimate.CompleteCount);
        Assert.Null(estimate.Sealed);   // one listing isn't a price
        Assert.Equal(5, estimate.Used.Count);
    }

    [Fact]
    public void Estimate_DropsOutliersAndOtherCurrencies()
    {
        var estimate = PriceEstimator.Estimate(Yellow,
        [
            L("Pokemon Yellow Game Boy", 30m), L("Pokemon Yellow Game Boy", 31m), L("Pokemon Yellow Game Boy", 29m),
            L("Pokemon Yellow Game Boy", 33m), L("Pokemon Yellow Game Boy", 500m), L("Pokemon Yellow Game Boy", 2m),
            L("Pokemon Yellow Game Boy", 10m, currency: "GBP"),
        ]);

        Assert.Equal(30.5m, estimate.Loose);
        Assert.Equal(4, estimate.LooseCount);
    }

    [Fact]
    public void Estimate_KeepsTheListingsThatNameTheGameBest()
    {
        var estimate = PriceEstimator.Estimate(Ocarina,
        [
            L("Zelda Ocarina of Time N64 PAL", 35m), L("The Legend of Zelda Ocarina of Time Nintendo 64", 40m),
            L("Zelda Majoras Mask N64", 60m), L("Zelda Majoras Mask Nintendo 64 PAL", 65m),
        ]);

        Assert.Equal(37.5m, estimate.Loose);
        Assert.Equal(2, estimate.LooseCount);
    }

    [Fact]
    public void Estimate_ASameListingOnTwoSitesCountsOnce()
    {
        var a = L("Pokemon Yellow Game Boy", 30m);
        var estimate = PriceEstimator.Estimate(Yellow, [a, a with { }, L("Pokemon Yellow Game Boy", 40m)]);
        Assert.Equal(2, estimate.LooseCount);
    }

    [Theory]
    [InlineData("Consola Game Boy Color PAL", PriceTier.Loose, true)]
    [InlineData("Game Boy Color en caja", PriceTier.Complete, true)]
    [InlineData("Game Boy Color con juegos", null, false)]
    [InlineData("Cargador Game Boy Color", null, false)]
    public void Consoles_AloneOrInTheirBox(string title, PriceTier? tier, bool fits)
    {
        var text = ListingText.Normalize(title);
        Assert.Equal(fits, PriceEstimator.Fits(GameBoyColor, text));
        if (fits)
        {
            Assert.Equal(tier, PriceEstimator.TierOf(ItemKind.Console, "cartridge", text, 3000));
        }
    }

    [Fact]
    public void Keywords_AreTheTypedWordsWhenSomeoneTypedThem()
    {
        var custom = Yellow with { Query = "Pokemon Amarillo Game Boy", CustomQuery = true };
        Assert.Equal(["pokemon", "amarillo"], PriceEstimator.Keywords(custom));
        Assert.Equal(["super", "mario", "64"], PriceEstimator.Keywords(new PricedProduct(ItemKind.Game, "n64", Region.Pal, "Super Mario 64", null, "super mario 64")));
    }

    [Fact]
    public void Median_EvenAndOdd()
    {
        Assert.Equal(2m, PriceEstimator.Median([3m, 1m, 2m]));
        Assert.Equal(2.5m, PriceEstimator.Median([1m, 2m, 3m, 4m]));
    }

    [Fact]
    public void DefaultQuery_NamesThePlatformTheWaysListingsDo()
    {
        Assert.Equal("pokemon yellow (game boy, gameboy, gb)", PriceService.DefaultQuery(ItemKind.Game, "Pokémon Yellow Version: Special Pikachu Edition", "gb", null));
        Assert.Equal("Game Boy Color atomic purple", PriceService.DefaultQuery(ItemKind.Console, "Game Boy Color", "gbc", "Atomic Purple"));
        Assert.Equal("pokemon yellow", PriceService.WithoutAlternatives("pokemon yellow (game boy, gameboy, gb)"));
    }

    [Fact]
    public void Shorten_KeepsSearchesUnderEbaysLimit()
    {
        Assert.Equal("pokemon yellow", EbayClient.Shorten("  pokemon yellow "));
        var longOne = string.Join(' ', Enumerable.Repeat("word", 30)) + " (game boy, gb)";
        var cut = EbayClient.Shorten(longOne);
        Assert.True(cut.Length <= EbayClient.MaxQuery);
        Assert.DoesNotContain("(", cut);
    }

    [Theory]
    [InlineData("Dark Souls III PC DVD PAL", true)]
    [InlineData("Dark Souls III Collector's Edition PC", false)]
    [InlineData("Dark Souls 3 III Edicion Coleccionista PC", false)]
    [InlineData("Dark Souls III Steelbook Edition PC", false)]
    [InlineData("Dark Souls III Limited Edition PC", false)]
    public void Fits_AnotherEditionIsAnotherProduct(string title, bool expected)
    {
        var souls = new PricedProduct(ItemKind.Game, "pc", Region.Pal, "Dark Souls III", null, "dark souls iii");
        Assert.Equal(expected, PriceEstimator.Fits(souls, ListingText.Normalize(title)));
    }

    [Fact]
    public void Fits_AnEditionTheItemNamesCounts()
    {
        var collector = new PricedProduct(ItemKind.Game, "pc", Region.Pal, "Dark Souls III", "Collector's Edition", "dark souls iii");
        Assert.True(PriceEstimator.Fits(collector, ListingText.Normalize("Dark Souls III Collector's Edition PC")));
    }

    [Theory]
    [InlineData("Consola PS5 PlayStation 5 825GB", true)]
    [InlineData("PlayStation 5 Slim consola", true)]
    [InlineData("Consola PS5 Pro 2TB", false)]
    [InlineData("PS5 Digital Edition consola", false)]
    [InlineData("PS5 consola + 2 juegos", false)]
    [InlineData("Pack PS5 con mando extra", false)]
    public void Fits_APlainConsoleIsNotAProOrAPack(string title, bool expected)
    {
        var ps5 = new PricedProduct(ItemKind.Console, "ps5", Region.Pal, "PlayStation 5", null, "PlayStation 5");
        Assert.Equal(expected, PriceEstimator.Fits(ps5, ListingText.Normalize(title)));
    }

    [Theory]
    [InlineData("Nintendo Switch Lite turquesa", true)]
    [InlineData("Nintendo Switch OLED blanca", false)]
    public void Fits_TheConsolesModel(string title, bool expected)
    {
        var lite = new PricedProduct(ItemKind.Console, "switch", Region.Pal, "Nintendo Switch Lite", "Lite", "Nintendo Switch Lite");
        Assert.Equal(expected, PriceEstimator.Fits(lite, ListingText.Normalize(title)));
    }

    [Fact]
    public void Fits_AConsoleEditionIsStillThatConsole()
    {
        var pokeball = new PricedProduct(ItemKind.Console, "3ds", Region.Pal, "Nintendo 2DS XL", "2DS XL Poké Ball Edition", "Nintendo 2DS XL");
        Assert.True(PriceEstimator.Fits(pokeball, ListingText.Normalize("New Nintendo 2DS XL Poke Ball Edition edicion limitada")));
    }

    [Theory]
    [InlineData("Consola PS5 + 2 juegos", true)]
    [InlineData("PS5 + mando extra", true)]
    [InlineData("Pokemon Yellow + manual", false)]
    [InlineData("Pokemon Yellow Game Boy + caja + instrucciones", false)]
    [InlineData("Pokemon Yellow Game Boy", false)]
    public void ComesWithMore_ReadsThePlus(string title, bool expected) =>
        Assert.Equal(expected, PriceEstimator.ComesWithMore(title));

    [Fact]
    public void EveryListingSaysWhyItDoesntCount()
    {
        var judged = PriceEstimator.Estimate(Yellow,
        [
            L("Pokemon Yellow Game Boy", 28m), L("Pokemon Yellow Game Boy", 30m), L("Pokemon Yellow Game Boy", 31m), L("Pokemon Yellow Game Boy", 32m),
            L("Pokemon Yellow repro Game Boy", 9m), L("Pokemon Yellow Game Boy Advance", 20m), L("Pokemon Yellow Game Boy", 400m), L("Pokemon Yellow Game Boy", 75m),
            L("Pokemon Yellow Game Boy + Pokemon Red", 60m),
        ]).Judged;

        Assert.Equal(9, judged.Count);
        Assert.Equal(4, judged.Count(static j => j.State == ListingState.Counted));
        Assert.Equal(2, judged.Count(static j => j.State == ListingState.Unsure));
        Assert.All(judged.Where(static j => j.State != ListingState.Counted), static j => Assert.False(string.IsNullOrEmpty(j.Reason)));
        Assert.Equal("Much dearer than the others", judged.Single(static j => j.Listing.Price == 400m).Reason);
        Assert.Equal(ListingState.LeftOut, judged.Single(static j => j.Listing.Price == 400m).State);
        Assert.Equal(ListingState.Unsure, judged.Single(static j => j.Listing.Price == 75m).State);
    }

    [Fact]
    public void WhatAPersonSaid_AlsoHoldsForTheSameTitleListedAgain()
    {
        var known = ListingMemory.Empty with
        {
            TitleVerdicts = new Dictionary<string, ListingVerdict> { [ListingText.Normalize("Pokemon Yellow Game Boy + Pokemon Red")] = ListingVerdict.Mine },
        };
        var estimate = PriceEstimator.Estimate(Yellow, [L("Pokemon Yellow Game Boy", 30m), L("Pokemon Yellow Game Boy + Pokemon Red!", 40m)], "EUR", known);
        Assert.Equal(35m, estimate.Loose);
    }

    [Theory]
    [InlineData(ItemKind.Console, "disc", "Sony PlayStation 5 Slim Disc Edition 1TB", 1000, PriceTier.Sealed)]
    [InlineData(ItemKind.Console, "disc", "Sony PlayStation 5 Slim Disc Edition 1TB", 3000, PriceTier.Loose)]
    [InlineData(ItemKind.Game, "disc", "Dark Souls III PS4", 1000, PriceTier.Sealed)]
    [InlineData(ItemKind.Game, "disc", "Dark Souls III PS4", 3000, PriceTier.Complete)]
    public void TierOf_NewIsItsOwnPrice(ItemKind kind, string media, string title, int condition, PriceTier expected) =>
        Assert.Equal(expected, PriceEstimator.TierOf(kind, media, ListingText.Normalize(title), condition));

    [Fact]
    public void TierOf_ANewCartridgeWithoutItsBoxDoesntCount() =>
        Assert.Null(PriceEstimator.TierOf(ItemKind.Game, "cartridge", ListingText.Normalize("Pokemon Emerald GBA"), 1000));

    [Theory]
    [InlineData("Consola Nintendo Switch 2 V2", true)]
    [InlineData("Nintendo Switch 2 The Legend of Zelda 40 Aniversario", false)]
    [InlineData("Nintendo Switch 2 Super Mario Jamboree", false)]
    [InlineData("Nintendo Switch 2 Joy-Con L/R", false)]
    [InlineData("PREORDER Console Switch 2", false)]
    public void Fits_APlainConsoleIsNotASpecialEdition(string title, bool expected)
    {
        var switch2 = new PricedProduct(ItemKind.Console, "switch2", Region.Pal, "Nintendo Switch 2", null, "Nintendo Switch 2");
        Assert.Equal(expected, PriceEstimator.Fits(switch2, ListingText.Normalize(title)));
    }
}
