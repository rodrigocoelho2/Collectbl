using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.Library.Platforms;
using Collectbl.Sdk.Models;

namespace Collectbl.Website.Helpers;

/// <summary>
/// Settings → Check the values: every item's value, and what makes it worth a second look (no price, few listings,
/// far above the rest of its platform or far from what was paid, a check that failed or is old).
/// </summary>
public static class ValueCheck
{
    /// <summary>Fewer listings than this behind a price, and it's flagged.</summary>
    public const int FewListings = 3;

    /// <summary>
    /// Every item with its flags, the ones to look at first.
    /// </summary>
    /// <param name="items">The account's items.</param>
    /// <param name="now">Now.</param>
    /// <returns>The rows.</returns>
    public static List<ValueRow> Rows(IEnumerable<ItemDTO> items, DateTimeOffset now)
    {
        var all = items.Where(static i => i.Status == ItemStatus.Owned).ToList();

        // The usual value of each platform and kind: a console isn't compared with its games.
        var usual = all.Where(static i => i.Value is > 0)
            .GroupBy(static i => (i.PlatformKey, i.Kind))
            .ToDictionary(static g => g.Key, static g => Median([.. g.Select(static i => i.Value!.Value)]));

        var rows = all.Select(item => Row(item, all.Count(i => i.PlatformKey == item.PlatformKey && i.Kind == item.Kind && i.Value is > 0),
            usual.GetValueOrDefault((item.PlatformKey, item.Kind)), now)).ToList();
        return [.. rows.OrderByDescending(static r => r.Severity).ThenByDescending(static r => r.Item.Value ?? 0m).ThenBy(static r => r.Item.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// One item's flags.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="peers">How many items of its platform and kind have a value (itself included).</param>
    /// <param name="usual">The median value of its platform and kind.</param>
    /// <param name="now">Now.</param>
    /// <returns>The row.</returns>
    public static ValueRow Row(ItemDTO item, int peers, decimal usual, DateTimeOffset now)
    {
        var flags = new List<ValueFlag>();
        var tier = Copies.Tier(item.Completeness);
        var count = tier switch
        {
            PriceTier.Loose => item.LooseCount,
            PriceTier.Complete => item.CompleteCount,
            PriceTier.Sealed => item.SealedCount,
            _ => 0,
        };
        if (item.Completeness == Completeness.Boxed)
        {
            count = item.LooseCount + item.CompleteCount;
        }

        if (item.ValueSource == ValueSource.Manual)
        {
            flags.Add(new ValueFlag("Your own value", ValueLevel.Info));
        }
        else if (item.Value is null)
        {
            flags.Add(new ValueFlag(item.Completeness is Completeness.Unknown or Completeness.PartsOnly
                ? "Nothing ticked under What you have"
                : item.CheckedAt is null ? "Not checked on eBay yet" : $"No price: too few {Label(tier)} listings", ValueLevel.Bad));
        }
        else if (count is > 0 and < FewListings)
        {
            flags.Add(new ValueFlag($"Only {count} {(count == 1 ? "listing" : "listings")}", ValueLevel.Warn));
        }

        if (item.PriceProblem is { } problem)
        {
            flags.Add(new ValueFlag("The last check failed: " + problem, ValueLevel.Bad));
        }

        if (item.Value is { } value && item.ValueSource != ValueSource.Manual)
        {
            if (peers >= 3 && usual > 0 && value >= usual * 4m && value - usual >= 60m)
            {
                flags.Add(new ValueFlag($"{Math.Round(value / usual, 0).ToString(CultureInfo.InvariantCulture)}× the usual {Platforms.Get(item.PlatformKey).Short} {(item.Kind == ItemKind.Console ? "console" : "game")} ({Fmt.Euro(usual)})", ValueLevel.Warn));
            }

            if (item.PaidPrice is > 0 and { } paid && (value >= paid * 4m || value <= paid / 4m) && Math.Abs(value - paid) >= 40m)
            {
                flags.Add(new ValueFlag($"Far from the {Fmt.Euro(paid)} you paid", ValueLevel.Warn));
            }

            if (item.Completeness == Completeness.Boxed && item.Complete is null && item.Loose is null)
            {
                flags.Add(new ValueFlag("Boxed, priced from the complete copies", ValueLevel.Info));
            }
        }

        if (item.CheckedAt is { } at && now - at > TimeSpan.FromDays(3))
        {
            flags.Add(new ValueFlag($"Not checked since {Fmt.ShortDate(at)}", ValueLevel.Warn));
        }

        return new ValueRow(item, flags, count, tier);
    }

    /// <summary>
    /// The flagged rows as plain text, one a line, to paste somewhere.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <returns>The text.</returns>
    public static string AsText(IEnumerable<ValueRow> rows) => string.Join('\n', rows.Where(static r => r.Severity >= ValueLevel.Warn).Select(static r =>
        string.Create(CultureInfo.InvariantCulture,
            $"{r.Item.Name} | {Platforms.Get(r.Item.PlatformKey).Short} | {Copies.Label(r.Item.Region)} | {Copies.Label(r.Item.Completeness)}{(r.Item.Variant is { } v ? " | " + v : string.Empty)} | value {Fmt.Euro(r.Item.Value)} | loose {Fmt.Euro(r.Item.Loose)} ({r.Item.LooseCount}), complete {Fmt.Euro(r.Item.Complete)} ({r.Item.CompleteCount}), sealed {Fmt.Euro(r.Item.Sealed)} ({r.Item.SealedCount}) | {string.Join("; ", r.Flags.Select(static f => f.Text))}")));

    private static string Label(PriceTier? tier) => tier switch
    {
        PriceTier.Loose => "loose",
        PriceTier.Complete => "complete-in-box",
        PriceTier.Sealed => "sealed",
        _ => string.Empty,
    };

    private static decimal Median(List<decimal> values)
    {
        values.Sort();
        var middle = values.Count / 2;
        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2m;
    }
}

/// <summary>How much a flag matters.</summary>
public enum ValueLevel
{
    /// <summary>Nothing to look at.</summary>
    None = 0,

    /// <summary>Good to know.</summary>
    Info = 1,

    /// <summary>Worth a look.</summary>
    Warn = 2,

    /// <summary>Something's wrong.</summary>
    Bad = 3,
}

/// <summary>A flag on an item's value.</summary>
/// <param name="Text">What it says.</param>
/// <param name="Level">How much it matters.</param>
public sealed record ValueFlag(string Text, ValueLevel Level);

/// <summary>An item on the value check.</summary>
/// <param name="Item">The item.</param>
/// <param name="Flags">Its flags.</param>
/// <param name="Listings">How many listings its price comes from.</param>
/// <param name="Tier">The price it's valued at.</param>
public sealed record ValueRow(ItemDTO Item, List<ValueFlag> Flags, int Listings, PriceTier? Tier)
{
    /// <summary>Gets the worst flag's level.</summary>
    public ValueLevel Severity => Flags.Count == 0 ? ValueLevel.None : Flags.Max(static f => f.Level);
}
