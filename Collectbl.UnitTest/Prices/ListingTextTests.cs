using Collectbl.WebApi.Features.Prices.Services;

namespace Collectbl.UnitTest.Prices;

/// <summary>
/// Reading listing titles: plain words, whole-word matching, the search words of a name, and which platform a title names.
/// </summary>
public sealed class ListingTextTests
{
    [Theory]
    [InlineData("Pokémon Amarillo - GAME BOY (PAL)", "pokemon amarillo game boy pal")]
    [InlineData("Zelda: Majora's Mask N64", "zelda majoras mask n64")]
    [InlineData("  Mario & Luigi  ", "mario and luigi")]
    [InlineData(null, "")]
    public void Normalize_KeepsOnlyPlainWords(string? title, string expected) => Assert.Equal(expected, ListingText.Normalize(title));

    [Theory]
    [InlineData("pokemon gb pal", "gb", true)]
    [InlineData("pokemon gba pal", "gb", false)]
    [InlineData("super mario 64", "mario 64", true)]
    [InlineData("super mario 64", "", false)]
    public void Has_MatchesWholeWords(string text, string phrase, bool expected) => Assert.Equal(expected, ListingText.Has(text, phrase));

    [Theory]
    [InlineData("The Legend of Zelda: A Link to the Past", "legend zelda")]
    [InlineData("Pokémon Yellow Version: Special Pikachu Edition", "pokemon yellow")]
    [InlineData("Super Mario 64", "super mario 64")]
    [InlineData("Metal Gear Solid", "metal gear solid")]
    public void SearchWords_ThePartBeforeTheColon(string name, string expected) => Assert.Equal(expected, ListingText.SearchWords(name));

    [Theory]
    [InlineData("pokemon gold game boy color pal", "gbc")]
    [InlineData("pokemon red game boy pal", "gb")]
    [InlineData("final fantasy x playstation 2 pal", "ps2")]
    [InlineData("metal gear solid playstation pal", "ps1")]
    [InlineData("mario kart wii u", "wiiu")]
    [InlineData("new super mario bros ds", "ds")]
    [InlineData("pokemon x 3ds", "3ds")]
    public void PlatformsIn_TheLongerNameWins(string title, string expected) => Assert.Equal(expected, Assert.Single(ListingText.PlatformsIn(title)));

    [Fact]
    public void PlatformsIn_NoPlatform_IsEmpty() => Assert.Empty(ListingText.PlatformsIn("pokemon amarillo pal esp"));
}
