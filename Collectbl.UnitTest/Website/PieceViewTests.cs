using Collectbl.Library.Enums;
using Shelf = Collectbl.Library.Platforms.Platforms;
using Collectbl.Website.Model;

namespace Collectbl.UnitTest.Website;

/// <summary>
/// Which form a piece takes, and whose plastic.
/// </summary>
public sealed class PieceViewTests
{
    [Theory]
    [InlineData(ItemKind.Game, "n64", "cart")]
    [InlineData(ItemKind.Game, "switch", "cart")]
    [InlineData(ItemKind.Game, "ps3", "disc")]
    [InlineData(ItemKind.Game, "psp", "disc")]
    [InlineData(ItemKind.Console, "gbc", "handheld")]
    [InlineData(ItemKind.Console, "n64", "home")]
    [InlineData(ItemKind.Accessory, "n64", "thing")]
    public void Shape_FollowsWhatItIs(ItemKind kind, string platform, string expected) =>
        Assert.Equal(expected, PieceView.Of(kind, Shelf.Get(platform), "x", null).Shape);

    [Theory]
    [InlineData("gba", "Pokémon Emerald Version", true)]
    [InlineData("gba", "Metroid Fusion", false)]
    [InlineData("ds", "Pokémon Black Version 2", false)]
    public void OnlyTheOldPokemonCartridges_AreInTheGamesColour(string platform, string name, bool expected) =>
        Assert.Equal(expected, PieceView.Of(ItemKind.Game, Shelf.Get(platform), name, null).OwnPlastic);
}
