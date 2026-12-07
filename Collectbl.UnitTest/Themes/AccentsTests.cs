using Collectbl.Library.Themes;

namespace Collectbl.UnitTest.Themes;

/// <summary>
/// The colour themes: only known keys are saved, anything else falls back to the default.
/// </summary>
public sealed class AccentsTests
{
    [Theory]
    [InlineData("amber", true)]
    [InlineData("iris", true)]
    [InlineData("Iris", false)]
    [InlineData("pink-ish", false)]
    [InlineData(null, false)]
    public void IsKnown_OnlyTheListedKeys(string? key, bool expected) => Assert.Equal(expected, Accents.IsKnown(key));

    [Theory]
    [InlineData("mint", "mint")]
    [InlineData(null, "amber")]
    [InlineData("", "amber")]
    [InlineData("<script>", "amber")]
    public void Normalize_FallsBackToTheDefault(string? key, string expected) => Assert.Equal(expected, Accents.Normalize(key));

    [Fact]
    public void All_HasTheDefaultFirst_AndUniqueKeys()
    {
        Assert.Equal(Accents.Default, Accents.All[0].Key);
        Assert.Equal(Accents.All.Count, Accents.All.Select(static a => a.Key).Distinct().Count());
        Assert.All(Accents.All, static a => Assert.Matches("^#[0-9A-F]{6}$", a.Color));
    }
}
