namespace Collectbl.Library.Prices;

/// <summary>
/// The sums behind a price: the middle one, a weighted middle, and the band most listings fall in.
/// </summary>
public static class PriceMath
{
    /// <summary>The median of some prices, to the cent.</summary>
    /// <param name="prices">The prices (at least one).</param>
    /// <returns>The median.</returns>
    public static decimal Median(IEnumerable<decimal> prices)
    {
        var ordered = prices.Order().ToList();
        var middle = ordered.Count / 2;
        var median = ordered.Count % 2 == 1 ? ordered[middle] : (ordered[middle - 1] + ordered[middle]) / 2m;
        return Math.Round(median, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The median with weights: a price of weight 3 counts like three listings at that price.
    /// </summary>
    /// <param name="prices">The prices and their weights (whole, 1 or more; at least one price).</param>
    /// <returns>The weighted median.</returns>
    public static decimal Median(IEnumerable<(decimal Price, int Weight)> prices) =>
        Median(prices.SelectMany(static p => Enumerable.Repeat(p.Price, Math.Max(1, p.Weight))));

    /// <summary>A price a given way up the ordered list (0.25: the first quarter).</summary>
    /// <param name="prices">The prices (at least one).</param>
    /// <param name="q">How far up, 0 to 1.</param>
    /// <returns>The price there.</returns>
    public static decimal Quantile(IEnumerable<decimal> prices, decimal q)
    {
        var sorted = prices.Order().ToList();
        var position = (sorted.Count - 1) * q;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
    }
}
