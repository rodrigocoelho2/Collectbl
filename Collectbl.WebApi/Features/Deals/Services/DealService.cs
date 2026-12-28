using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.Library.Platforms;
using Collectbl.Library.Prices;
using Collectbl.Library.Services;
using Collectbl.Library.Sets;
using Collectbl.WebApi.Extensions.Globalization;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Deals.Models.DTOs;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Items.Repositories;
using Collectbl.WebApi.Features.Items.Services;
using Collectbl.WebApi.Features.Prices.Models.Entities;
using Collectbl.WebApi.Features.Prices.Repositories;
using Collectbl.WebApi.Features.Prices.Services;

namespace Collectbl.WebApi.Features.Deals.Services;

/// <summary>
/// "I'm in a shop": what something usually goes for, and whether there's already one at home.
/// </summary>
internal interface IDealService
{
    /// <summary>What to know before paying for something.</summary>
    /// <param name="item">The thing.</param>
    /// <returns>What it goes for, loose, complete and sealed.</returns>
    Task<ServiceApiResponse<DealDTO>> CheckAsync(DealRequest item);
}

/// <summary>
/// The deals, over the items and the price guide.
/// </summary>
/// <param name="itemRepository">Items and products.</param>
/// <param name="priceRepository">The price guide.</param>
/// <param name="priceService">Checks eBay.</param>
/// <param name="days">Today, locally.</param>
/// <param name="globalizationHelper">Messages.</param>
internal sealed class DealService(
    IItemRepository itemRepository,
    IPriceRepository priceRepository,
    PriceService priceService,
    LocalDays days,
    IGlobalizationHelper globalizationHelper) : IDealService
{
    /// <inheritdoc />
    public async Task<ServiceApiResponse<DealDTO>> CheckAsync(DealRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return ServiceApiResponse<DealDTO>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.NoRecordsFound), item.UserId ?? "Identifier"));
        }

        var name = ItemRules.Clean(item.Name);
        if (name is null or { Length: > 300 })
        {
            var error = await globalizationHelper.ValidationErrorAsync("Name", name is null ? nameof(TranslationKeys.RequiredField) : nameof(TranslationKeys.TooLong), 300);
            return ServiceApiResponse<DealDTO>.ValidationProblems(error.Message).AddError("Name", error.Message);
        }

        if (!Platforms.IsKnown(item.PlatformKey))
        {
            var error = await globalizationHelper.ValidationErrorAsync("Platform", nameof(TranslationKeys.PlatformUnknown));
            return ServiceApiResponse<DealDTO>.ValidationProblems(error.Message).AddError("Platform", error.Message);
        }

        if (!priceService.Enabled)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesOff));
            return ServiceApiResponse<DealDTO>.ValidationProblems(message).AddError(string.Empty, message);
        }

        var kind = Enum.IsDefined(item.Kind) ? item.Kind : ItemKind.Game;
        var region = Enum.IsDefined(item.Region) ? item.Region : Region.Pal;
        var platformKey = Platforms.Get(item.PlatformKey).Key;
        var igdbId = kind == ItemKind.Game ? item.IgdbId : null;
        var productId = await itemRepository.UpsertProductAsync(new ProductSave(
            ItemRules.ProductKey(kind, igdbId, name, platformKey, region, null),
            (byte)kind,
            igdbId,
            name,
            platformKey,
            (byte)region,
            null,
            ItemRules.Clean(item.CoverImageId),
            item.Year is >= 1950 and <= 2100 ? (short)item.Year.Value : null));
        var problem = (await priceRepository.GetAsync(productId))?.CheckedAt is null ? await priceService.RefreshAsync(productId) : null;
        if (problem is null)
        {
            await priceService.RefreshIfStaleAsync(productId);
        }

        var listings = await priceRepository.ListingsAsync(productId);
        var items = (await itemRepository.ListAsync(id, days.Today)).Select(ItemRules.ToDTO).ToList();
        var deal = Build(name, platformKey, productId, igdbId, items);
        deal.CoverImageId = ItemRules.Clean(item.CoverImageId);
        deal.Prices = Prices(listings, DateTime.UtcNow);
        if (deal.Prices.Count == 0)
        {
            deal.Problem = problem is null
                ? "Too few on eBay right now to say what it goes for."
                : await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesUnreachable), problem);
        }

        return ServiceApiResponse<DealDTO>.Success(deal);
    }

    /// <summary>
    /// What it goes for in each condition, with the band half the listings are in.
    /// </summary>
    /// <param name="listings">The product's listings kept.</param>
    /// <param name="now">Now (UTC).</param>
    /// <returns>The prices (only the ones known).</returns>
    internal static List<DealPriceDTO> Prices(IReadOnlyList<ListingRow> listings, DateTime now)
    {
        var prices = new List<DealPriceDTO>();
        foreach (var tier in new[] { PriceTier.Loose, PriceTier.Complete, PriceTier.Sealed })
        {
            if (PriceService.PriceFrom(listings, tier, null, now) is not { } price)
            {
                continue;
            }

            var used = listings
                .Where(l => l.Tier == (byte)tier && l.State == (byte)ListingState.Counted && l.Verdict != (byte)ListingVerdict.NotMine && (l.GoneAt is null || PriceService.IsSold(l, now)))
                .Select(static l => l.Price)
                .ToList();
            prices.Add(new DealPriceDTO
            {
                Tier = tier,
                Price = price,
                Low = Math.Min(price, Math.Round(PriceMath.Quantile(used, 0.25m), 2)),
                High = Math.Max(price, Math.Round(PriceMath.Quantile(used, 0.75m), 2)),
                Count = used.Count,
                Trust = Copies.Trust(used.Count),
            });
        }

        return prices;
    }

    // Whether it's already at home (the same product, or the same game in another region) or wanted, and the set it's in.
    private static DealDTO Build(string name, string platformKey, int productId, int? igdbId, IReadOnlyList<ItemDTO> items)
    {
        bool Same(ItemDTO i) => i.ProductId == productId || (igdbId is not null && i.IgdbId == igdbId && i.PlatformKey == platformKey);
        var owned = items.Where(i => i.Status == ItemStatus.Owned && Same(i)).MaxBy(static i => i.Value ?? 0m);
        var wanted = items.FirstOrDefault(i => i.Status == ItemStatus.Wishlist && Same(i));
        var deal = new DealDTO
        {
            Name = name,
            PlatformKey = platformKey,
            OwnedItemId = owned?.Id,
            OwnedCompleteness = owned?.Completeness,
            WishlistItemId = wanted?.Id,
            TargetPrice = wanted?.TargetPrice,
        };
        var set = GameSets.All.FirstOrDefault(s => GameSets.Match(s, platformKey, name) is not null);
        if (set is not null)
        {
            deal.SetName = set.Name;
            deal.SetTotal = set.Entries.Count;
            deal.SetHave = items
                .Where(static i => i.Status == ItemStatus.Owned && i.Kind == ItemKind.Game)
                .Select(i => GameSets.Match(set, i.PlatformKey, i.Name)?.Key)
                .OfType<string>()
                .Distinct()
                .Count();
        }

        return deal;
    }
}
