using Collectbl.Website.Helpers;
using Collectbl.Website.Model;

namespace Collectbl.UnitTest.Website;

/// <summary>
/// The Website's own rules: prices as people type them, euros as the pages show them, and the charts.
/// </summary>
public sealed class WebsiteTests
{
    [Theory]
    [InlineData("9.80", 9.80)]
    [InlineData("9,80", 9.80)]
    [InlineData("€ 95", 95)]
    [InlineData("1.234,50", 1234.50)]
    [InlineData("1,234.50", 1234.50)]
    [InlineData("1.234", 1234)]
    [InlineData("12,5", 12.5)]
    public void ReadPrice_AsPeopleTypeIt(string typed, double expected) => Assert.Equal((decimal)expected, ItemForm.ReadPrice(typed));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ReadPrice_EmptyIsNoValue(string? typed) => Assert.Null(ItemForm.ReadPrice(typed));

    [Theory]
    [InlineData(95, "€95")]
    [InlineData(9.8, "€9.80")]
    [InlineData(3940, "€3,940")]
    [InlineData(120.4, "€120")]
    [InlineData(-12, "−€12")]
    public void Euro(double amount, string expected) => Assert.Equal(expected, Fmt.Euro((decimal)amount));

    [Fact]
    public void Charts_ARangeStartsAtItsLeftEdge()
    {
        var today = new DateOnly(2026, 12, 3);
        var points = new List<(DateOnly, decimal)> { (new DateOnly(2026, 1, 1), 100m), (new DateOnly(2026, 11, 20), 150m), (today, 160m) };
        var range = Charts.InRange(points, 31, today);
        Assert.Equal(3, range.Count);
        Assert.Equal(new DateOnly(2026, 11, 2), range[0].Day);
        Assert.Equal(100m, range[0].Value);

        var (line, area) = Charts.Paths(range, 800, 180);
        Assert.StartsWith("M0 ", line);
        Assert.Contains("L800 ", line);
        Assert.Contains("Z", area);
        Assert.Equal((string.Empty, string.Empty), Charts.Paths([], 800, 180));
    }
}
