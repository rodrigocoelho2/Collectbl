using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Items.Models.Entities;
using Collectbl.WebApi.Features.Prices.Models.Entities;
using Collectbl.WebApi.Features.Prices.Services;

namespace Collectbl.WebApi.Features.Items.Services;

/// <summary>
/// The rules about items that don't need the database: what a copy is worth, how its price moved, which product it
/// is, and how a row becomes what the Website gets.
/// </summary>
internal static class ItemRules
{
    /// <summary>The highest price accepted (paid, value, alert).</summary>
    public const decimal MaxPrice = 99_999m;

    // Check asks about a listing only when it moves the value by this much, and by this share of it; and only so many an item.
    private const decimal MinChange = 3m;
    private const decimal MinChangeShare = 0.05m;
    private const int MaxPerItem = 2;

    /// <summary>How long a product's key can be.</summary>
    private const int KeyLength = 200;

    /// <summary>
    /// What an item is worth (owned) or costs (wishlist): the value the person typed, else the guide's for how
    /// complete it is.
    /// </summary>
    /// <param name="row">The item.</param>
    /// <returns>The value and where it comes from.</returns>
    public static (decimal? Value, ValueSource Source) Value(ItemRow row)
    {
        if (row.ManualValue is { } manual)
        {
            return (manual, ValueSource.Manual);
        }

        var guide = Copies.Value(Completeness(row), row.Loose, row.Complete, row.Sealed);
        return guide is null ? (null, ValueSource.None) : (guide, ValueSource.Guide);
    }

    /// <summary>How complete an item is.</summary>
    /// <param name="row">The item.</param>
    /// <returns>The completeness.</returns>
    public static Completeness Completeness(ItemRow row) => Copies.Of(row.HasItem, row.HasBox, row.HasManual, row.IsSealed);

    /// <summary>
    /// How the guide's price for this item's completeness moved since the day compared with, in % (one decimal).
    /// </summary>
    /// <param name="row">The item (with the prices then).</param>
    /// <returns>The change, or null when either price is missing.</returns>
    public static decimal? Trend(ItemRow row)
    {
        var (now, then) = Copies.Tier(Completeness(row)) switch
        {
            PriceTier.Loose => (row.Loose, row.LooseThen),
            PriceTier.Complete => (row.Complete, row.CompleteThen),
            PriceTier.Sealed => (row.Sealed, row.SealedThen),
            _ => ((decimal?)null, (decimal?)null),
        };
        return now is { } n && then is { } t && t > 0 ? Math.Round((n - t) / t * 100m, 1, MidpointRounding.AwayFromZero) : null;
    }

    /// <summary>
    /// The key of the product an item is: one game on one platform in one region (and edition), one console model,
    /// one thing typed in by hand. Two people with the same key share the price guide.
    /// </summary>
    /// <param name="kind">What it is.</param>
    /// <param name="igdbId">IGDB's id (games from the catalog).</param>
    /// <param name="name">The name.</param>
    /// <param name="platformKey">The platform.</param>
    /// <param name="region">The region.</param>
    /// <param name="variant">The edition or colour.</param>
    /// <returns>The key.</returns>
    public static string ProductKey(ItemKind kind, int? igdbId, string name, string platformKey, Region region, string? variant)
    {
        var regionPart = ((int)region).ToString(CultureInfo.InvariantCulture);
        var variantPart = string.IsNullOrWhiteSpace(variant) ? string.Empty : "-" + Slug(variant);
        var key = kind switch
        {
            ItemKind.Game when igdbId is { } id => $"g{id.ToString(CultureInfo.InvariantCulture)}-{platformKey}-{regionPart}{variantPart}",
            ItemKind.Console => $"c-{platformKey}-{regionPart}{variantPart}",
            _ => $"m{((int)kind).ToString(CultureInfo.InvariantCulture)}-{platformKey}-{regionPart}-{Slug(name)}{variantPart}",
        };
        return key.Length <= KeyLength ? key : key[..KeyLength];
    }

    /// <summary>
    /// A text as a key part: its plain words joined by dashes.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>"atomic-purple".</returns>
    public static string Slug(string? text) => ListingText.Normalize(text).Replace(' ', '-');

    /// <summary>
    /// The text to keep from what was typed: trimmed, null when empty.
    /// </summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The text, or null.</returns>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Whether a price is one Collectbl accepts (empty is fine).</summary>
    /// <param name="price">The price.</param>
    /// <returns>True when it's empty or between 0 and <see cref="MaxPrice"/>.</returns>
    public static bool IsPrice(decimal? price) => price is null || (price >= 0 && price <= MaxPrice);

    /// <summary>
    /// Maps a row to what the Website gets.
    /// </summary>
    /// <param name="row">The item.</param>
    /// <returns>The DTO.</returns>
    public static ItemDTO ToDTO(ItemRow row)
    {
        var (value, source) = Value(row);
        return new ItemDTO
        {
            Id = row.ItemID,
            ProductId = row.ProductID,
            Kind = Enum.IsDefined((ItemKind)row.Kind) ? (ItemKind)row.Kind : ItemKind.Other,
            Status = Enum.IsDefined((ItemStatus)row.Status) ? (ItemStatus)row.Status : ItemStatus.Owned,
            Name = row.Name,
            PlatformKey = row.PlatformKey,
            Region = Enum.IsDefined((Region)row.Region) ? (Region)row.Region : Region.Other,
            Variant = row.Variant,
            IgdbId = row.IgdbID,
            CoverImageId = row.CoverImageID,
            Year = row.ReleaseYear,
            HasItem = row.HasItem,
            HasBox = row.HasBox,
            HasManual = row.HasManual,
            HasExtras = row.HasExtras,
            IsSealed = row.IsSealed,
            Completeness = Completeness(row),
            Condition = row.Condition is { } c && Enum.IsDefined((ItemCondition)c) ? (ItemCondition)c : null,
            PaidPrice = row.PaidPrice,
            PaidOn = row.PaidOn is { } on ? DateOnly.FromDateTime(on) : null,
            BoughtFrom = row.BoughtFrom,
            Location = row.Location,
            Notes = row.Notes,
            ManualValue = row.ManualValue,
            TargetPrice = row.TargetPrice,
            Value = value,
            ValueSource = source,
            Trend = Trend(row),
            Loose = row.Loose,
            LooseCount = row.LooseCount,
            Complete = row.Complete,
            CompleteCount = row.CompleteCount,
            Sealed = row.Sealed,
            SealedCount = row.SealedCount,
            CheckedAt = row.CheckedAt is { } at ? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : null,
            PriceProblem = row.Problem,
            AddedAt = new DateTimeOffset(DateTime.SpecifyKind(row.AddedAt, DateTimeKind.Utc)),
        };
    }

    /// <summary>A listing kept, as the Website gets it.</summary>
    /// <param name="row">The listing.</param>
    /// <returns>The DTO.</returns>
    public static ListingDTO ToListing(ListingRow row) => new()
    {
        Id = row.ListingID,
        Title = row.Title,
        Price = row.Price,
        Tier = row.Tier is { } tier ? (PriceTier)tier : null,
        Url = row.Url,
        State = (ListingState)row.State,
        Reason = row.Reason,
        Verdict = (ListingVerdict)row.Verdict,
        GoneOn = row.GoneAt is { } at ? DateOnly.FromDateTime(at) : null,
    };

    /// <summary>
    /// What Check asks: the listings the guide isn't sure of and what each would do to the value of the copy, the
    /// biggest change first. One that would hardly move the value (or is about another condition than the copy's) isn't asked.
    /// </summary>
    /// <param name="items">The items owned and wanted.</param>
    /// <param name="listings">The listings of the products with something to ask.</param>
    /// <param name="now">Now (UTC).</param>
    /// <returns>The questions.</returns>
    public static List<QuestionDTO> Questions(IReadOnlyList<ItemRow> items, IReadOnlyList<ListingRow> listings, DateTime now)
    {
        var questions = new List<(QuestionDTO Question, decimal Change)>();
        foreach (var product in listings.GroupBy(static l => l.ProductID))
        {
            var item = items.Where(i => i.ProductID == product.Key && i.ManualValue is null).OrderBy(static i => i.Status).ThenByDescending(static i => i.HasBox).FirstOrDefault();
            if (item is null)
            {
                continue;
            }

            var completeness = Completeness(item);
            decimal? Price(PriceTier tier, ListingRow? plus) => PriceService.PriceFrom(product, tier, plus is not null && plus.Tier == (byte)tier ? plus : null, now);
            decimal? Value(ListingRow? plus) => Copies.Value(completeness, Price(PriceTier.Loose, plus), Price(PriceTier.Complete, plus), Price(PriceTier.Sealed, plus));

            var before = Value(null);
            foreach (var listing in product.Where(static l => l.State == (byte)ListingState.Unsure && l.Verdict == 0 && l.GoneAt is null))
            {
                var after = Value(listing);
                if (after is null || Math.Abs(after.Value - (before ?? 0m)) < Math.Max(MinChange, (before ?? 0m) * MinChangeShare))
                {
                    continue;   // whatever the answer, the value stays about the same: not worth asking
                }

                questions.Add((new QuestionDTO
                {
                    ItemId = item.ItemID,
                    Name = item.Name,
                    PlatformKey = item.PlatformKey,
                    Variant = item.Variant,
                    CoverImageId = item.CoverImageID,
                    Kind = (ItemKind)item.Kind,
                    Completeness = completeness,
                    Listing = ToListing(listing),
                    ValueNow = before,
                    ValueIf = after,
                }, Math.Abs(after.Value - (before ?? 0m))));
            }
        }

        return [.. questions
            .GroupBy(static q => q.Question.ItemId)
            .SelectMany(static g => g.OrderByDescending(static q => q.Change).Take(MaxPerItem))
            .OrderByDescending(static q => q.Change)
            .Select(static q => q.Question)];
    }

    /// <summary>
    /// The home page's numbers from every item of an account (the chart's points are added by the caller).
    /// </summary>
    /// <param name="items">Every item.</param>
    /// <returns>The home page without the chart.</returns>
    public static HomeDTO Home(IReadOnlyList<ItemDTO> items)
    {
        var owned = items.Where(static i => i.Status == ItemStatus.Owned).ToList();
        var wishlist = items.Where(static i => i.Status == ItemStatus.Wishlist).ToList();
        var bought = owned.Where(static i => i.PaidPrice is not null && i.Value is not null).ToList();
        var gainBase = bought.Sum(static i => i.PaidPrice!.Value);

        return new HomeDTO
        {
            Value = owned.Sum(static i => i.Value ?? 0m),
            Paid = owned.Sum(static i => i.PaidPrice ?? 0m),
            Gain = bought.Sum(static i => i.Value!.Value) - gainBase,
            GainBase = gainBase,
            Items = owned.Count,
            Games = owned.Count(static i => i.Kind == ItemKind.Game),
            Consoles = owned.Count(static i => i.Kind == ItemKind.Console),
            Extras = owned.Count(static i => i.Kind is ItemKind.Accessory or ItemKind.Other),
            CompleteGames = owned.Count(static i => i.Kind == ItemKind.Game && i.Completeness is Collectbl.Library.Enums.Completeness.Complete or Collectbl.Library.Enums.Completeness.Sealed),
            Unpriced = owned.Count(static i => i.Value is null),
            Wishlist = wishlist.Count,
            WishlistUnderTarget = wishlist.Count(static i => i.TargetPrice is { } target && i.Value is { } price && price <= target),
            Platforms = [.. owned
                .GroupBy(static i => i.PlatformKey)
                .Select(static g => new PlatformValueDTO { Key = g.Key, Value = g.Sum(static i => i.Value ?? 0m), Count = g.Count() })
                .OrderByDescending(static p => p.Value)
                .ThenByDescending(static p => p.Count)],
            Top = [.. owned.Where(static i => i.Value is not null).OrderByDescending(static i => i.Value).ThenBy(static i => i.Name).Take(5)],
            Recent = [.. owned.OrderByDescending(static i => i.AddedAt).ThenByDescending(static i => i.Id).Take(8)],
        };
    }
}
