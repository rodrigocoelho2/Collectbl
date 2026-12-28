using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.Library.Prices;
using Collectbl.Sdk.Models;
using Collectbl.Website.Helpers;

namespace Collectbl.Website.Model;

/// <summary>A listing on the price strip.</summary>
/// <param name="Listing">The listing.</param>
/// <param name="X">Where it is on the strip, in % from the left.</param>
/// <param name="Row">Which of the three rows it's in, so dots at the same price don't cover each other.</param>
/// <param name="Counts">Whether it counts for the price.</param>
public sealed record PriceDot(ListingDTO Listing, decimal X, int Row, bool Counts);

/// <summary>Listings left out for the same reason.</summary>
/// <param name="Reason">Why.</param>
/// <param name="Listings">The listings, cheapest first.</param>
public sealed record LeftOutGroup(string Reason, IReadOnlyList<ListingDTO> Listings);

/// <summary>
/// An item's price, explained: every listing a dot, the band most of them fall in, the middle, how much to trust it
/// and what was left out.
/// </summary>
public sealed class PriceView
{
    /// <summary>The most counted listings drawn as dots; with more, a sample spread over them all.</summary>
    internal const int MaxDots = 42;

    /// <summary>Gets the data.</summary>
    public required ItemDetailDTO Detail { get; init; }

    /// <summary>Gets the item.</summary>
    public ItemDTO Item => Detail.Item;

    /// <summary>Gets the dots, cheapest first.</summary>
    public IReadOnlyList<PriceDot> Dots { get; init; } = [];

    /// <summary>Gets the cheapest price that counts.</summary>
    public decimal Low { get; init; }

    /// <summary>Gets the dearest price that counts.</summary>
    public decimal High { get; init; }

    /// <summary>Gets where the band of the middle half starts, in %.</summary>
    public decimal BandFrom { get; init; }

    /// <summary>Gets how wide that band is, in %.</summary>
    public decimal BandWidth { get; init; }

    /// <summary>Gets where the guide's price is, in % (null: no price).</summary>
    public decimal? Middle { get; init; }

    /// <summary>Gets how many listings count.</summary>
    public int Count { get; init; }

    /// <summary>Gets how many of those were probably sold.</summary>
    public int Sold { get; init; }

    /// <summary>Gets how much the price can be trusted.</summary>
    public PriceTrust Trust => Copies.Trust(Count);

    /// <summary>Gets the listings left out, by reason, the most common first.</summary>
    public IReadOnlyList<LeftOutGroup> LeftOut { get; init; } = [];

    /// <summary>Gets what the missing parts would add ("Find its box and manual and it's worth about €210: €155 more."), or null.</summary>
    public string? Finish { get; init; }

    /// <summary>
    /// Works out what to draw.
    /// </summary>
    /// <param name="detail">The item's page data.</param>
    /// <returns>The view.</returns>
    public static PriceView Of(ItemDetailDTO detail)
    {
        var item = detail.Item;
        var tiers = Tiers(item.Completeness);
        var mine = detail.Listings.Where(l => l.Tier is { } tier && tiers.Contains(tier)).OrderBy(static l => l.Price).ToList();
        var counted = mine.Where(static l => l.State == ListingState.Counted && l.Verdict != ListingVerdict.NotMine).ToList();
        var doubtful = mine.Where(static l => l.State == ListingState.Unsure || l.Verdict == ListingVerdict.NotMine).ToList();
        var drawn = Sample(counted).Concat(doubtful).OrderBy(static l => l.Price).ThenBy(static l => l.Id, StringComparer.Ordinal).ToList();

        // The strip goes from the cheapest to the dearest that count; a doubtful one far off sits at its edge.
        var range = counted.Count > 1 ? counted : drawn;
        var low = range.Count > 0 ? range[0].Price : 0m;
        var high = range.Count > 0 ? range[^1].Price : 0m;
        decimal At(decimal price) => high > low ? Math.Round(Math.Clamp(12m + ((price - low) / (high - low) * 76m), 2m, 98m), 2) : price < low ? 2m : price > high ? 98m : 50m;

        var prices = counted.Select(static l => l.Price).ToList();
        var from = prices.Count > 0 ? At(PriceMath.Quantile(prices, 0.25m)) : 0m;
        var to = prices.Count > 0 ? At(PriceMath.Quantile(prices, 0.75m)) : 0m;
        var guide = Copies.Value(item.Completeness, item.Loose, item.Complete, item.Sealed);
        var onStrip = doubtful.ToHashSet();
        return new PriceView
        {
            Detail = detail,
            Dots = [.. drawn.Select((l, i) => new PriceDot(l, At(l.Price), i % 3, l.State == ListingState.Counted && l.Verdict != ListingVerdict.NotMine))],
            Low = low,
            High = high,
            BandFrom = Math.Max(0m, from - 3m),
            BandWidth = prices.Count > 0 ? Math.Min(100m, to + 3m) - Math.Max(0m, from - 3m) : 0m,
            Middle = guide is { } price && drawn.Count > 0 ? At(price) : null,
            Count = Copies.Listings(item.Completeness, item.LooseCount, item.CompleteCount, item.SealedCount),
            Sold = counted.Count(static l => l.GoneOn is not null),
            LeftOut = [.. detail.Listings
                .Where(l => l.State != ListingState.Counted && !onStrip.Contains(l) && l.GoneOn is null)
                .GroupBy(static l => l.Reason ?? "Something else")
                .Select(static g => new LeftOutGroup(g.Key, [.. g.OrderBy(static l => l.Price)]))
                .OrderByDescending(static g => g.Listings.Count)
                .ThenBy(static g => g.Reason, StringComparer.Ordinal)],
            Finish = FinishOf(item),
        };
    }

    /// <summary>What the missing parts would add to the value.</summary>
    /// <param name="item">The item.</param>
    /// <returns>A sentence, or null when nothing is missing or its price isn't known.</returns>
    internal static string? FinishOf(ItemDTO item)
    {
        if (item.IsSealed || item.ManualValue is not null || item.Kind is not (ItemKind.Game or ItemKind.Console) || !item.HasItem)
        {
            return null;
        }

        var missing = (item.HasBox, item.HasManual) switch
        {
            (false, false) => item.Kind == ItemKind.Console ? "its box" : "its box and manual",
            (false, true) => "its box",
            (true, false) => "its manual",
            _ => null,
        };
        if (missing is null)
        {
            return "Everything that came in the box is here.";
        }

        return item.Complete is { } whole && item.Value is { } now && whole > now
            ? $"Find {missing} and it's worth about {Fmt.Euro(whole)}: {Fmt.Euro(whole - now)} more."
            : null;
    }

    private static PriceTier[] Tiers(Completeness completeness) => completeness == Completeness.Boxed
        ? [PriceTier.Loose, PriceTier.Complete]
        : [Copies.Tier(completeness) ?? PriceTier.Loose];

    // At most MaxDots of them, spread evenly from the cheapest to the dearest (both kept).
    private static IEnumerable<ListingDTO> Sample(List<ListingDTO> listings) => listings.Count <= MaxDots
        ? listings
        : Enumerable.Range(0, MaxDots).Select(i => listings[i * (listings.Count - 1) / (MaxDots - 1)]);
}
