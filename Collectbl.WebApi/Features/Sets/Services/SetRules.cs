using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Library.Sets;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Sets.Models.DTOs;
using Collectbl.WebApi.Features.Sets.Repositories;

namespace Collectbl.WebApi.Features.Sets.Services;

/// <summary>
/// The rules about sets that don't need the database.
/// </summary>
internal static class SetRules
{
    /// <summary>
    /// The sets an account has at least one game of, the closest to done first; finished ones last.
    /// </summary>
    /// <param name="items">Every item of the account.</param>
    /// <param name="products">The products that price the missing games.</param>
    /// <returns>The sets.</returns>
    public static List<SetDTO> Build(IReadOnlyList<ItemDTO> items, IReadOnlyList<SetProductRow> products)
    {
        var priced = products.ToDictionary(static p => p.EntryKey, StringComparer.Ordinal);
        var games = items.Where(static i => i.Kind == ItemKind.Game && i.Status is ItemStatus.Owned or ItemStatus.Wishlist).ToList();
        var sets = new List<SetDTO>();
        foreach (var set in GameSets.All)
        {
            // The best copy of each game; owned before wanted.
            var mine = games
                .Select(item => (Item: item, Entry: GameSets.Match(set, item.PlatformKey, item.Name)))
                .Where(static m => m.Entry is not null)
                .GroupBy(static m => m.Entry!.Key)
                .ToDictionary(static g => g.Key, static g => g.Select(static m => m.Item).OrderBy(static i => i.Status).ThenByDescending(static i => i.Value ?? 0m).First(), StringComparer.Ordinal);
            var owned = mine.Values.Where(static i => i.Status == ItemStatus.Owned).ToList();
            if (owned.Count == 0)
            {
                continue;
            }

            var tier = TierOf(owned);
            var dto = new SetDTO { Key = set.Key, Name = set.Name, Have = owned.Count, Value = owned.Sum(static i => i.Value ?? 0m), Tier = tier };
            foreach (var entry in set.Entries)
            {
                var item = mine.GetValueOrDefault(entry.Key);
                var product = priced.GetValueOrDefault(entry.Key);
                var isOwned = item?.Status == ItemStatus.Owned;
                var price = isOwned
                    ? item!.Value
                    : item is not null
                        ? Of(tier, item.Loose, item.Complete, item.Sealed)
                        : product is null ? null : Of(tier, product.Loose, product.Complete, product.Sealed);
                dto.Games.Add(new SetGameDTO
                {
                    Key = entry.Key,
                    Name = item?.Name ?? product?.Name ?? entry.Name,
                    Short = entry.Short,
                    PlatformKey = entry.PlatformKey,
                    ItemId = item?.Id,
                    Owned = isOwned,
                    Wishlisted = item is not null && !isOwned,
                    IgdbId = item?.IgdbId ?? product?.IgdbID,
                    CoverImageId = item?.CoverImageId ?? product?.CoverImageID,
                    Year = item?.Year ?? product?.ReleaseYear,
                    Price = price,
                });
                if (!isOwned)
                {
                    dto.ToFinish += price ?? 0m;
                    dto.Unpriced += price is null ? 1 : 0;
                }
            }

            sets.Add(dto);
        }

        return [.. sets
            .OrderBy(static s => s.Have == s.Games.Count)
            .ThenByDescending(static s => s.Have / (double)s.Games.Count)
            .ThenBy(static s => s.Name, StringComparer.Ordinal)];
    }

    /// <summary>
    /// Which price the missing games of a set are at: complete when most owned copies are, else loose.
    /// </summary>
    /// <param name="owned">The owned copies.</param>
    /// <returns>The tier.</returns>
    internal static PriceTier TierOf(IReadOnlyList<ItemDTO> owned) =>
        owned.Count(static i => i.Completeness is Completeness.Complete or Completeness.Sealed) * 2 > owned.Count ? PriceTier.Complete : PriceTier.Loose;

    /// <summary>
    /// The missing games that need a look: no product yet, or a price from more than <paramref name="maxDays"/> days ago.
    /// </summary>
    /// <param name="sets">The sets.</param>
    /// <param name="products">The products known.</param>
    /// <param name="now">Now (UTC).</param>
    /// <param name="maxDays">How old a price may be.</param>
    /// <returns>The games, with their product when there is one.</returns>
    internal static List<(SetEntry Entry, SetProductRow? Product)> Due(IReadOnlyList<SetDTO> sets, IReadOnlyList<SetProductRow> products, DateTime now, int maxDays)
    {
        var known = products.ToDictionary(static p => p.EntryKey, StringComparer.Ordinal);
        var missing = sets.SelectMany(static s => s.Games).Where(static g => g.ItemId is null).Select(static g => g.Key).ToHashSet(StringComparer.Ordinal);
        return [.. GameSets.All
            .SelectMany(static s => s.Entries)
            .Where(e => missing.Contains(e.Key))
            .DistinctBy(static e => e.Key)
            .Select(e => (Entry: e, Product: known.GetValueOrDefault(e.Key)))
            .Where(e => e.Product?.CheckedAt is not { } at || now - at > TimeSpan.FromDays(maxDays))];
    }

    // The price at a tier; the other one of loose and complete rather than none for discs, which are rarely sold loose.
    private static decimal? Of(PriceTier tier, decimal? loose, decimal? complete, decimal? sealedPrice) =>
        tier == PriceTier.Loose ? loose ?? complete : complete ?? sealedPrice;
}
