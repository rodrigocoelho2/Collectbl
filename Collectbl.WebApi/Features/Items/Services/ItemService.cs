using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Library.Services;
using Collectbl.Library.Validation;
using Collectbl.WebApi.Extensions.Globalization;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Items.Models.Entities;
using Collectbl.WebApi.Features.Items.Repositories;
using Collectbl.WebApi.Features.Prices.Repositories;
using Collectbl.WebApi.Features.Prices.Services;
using Collectbl.WebApi.Features.Values.Repositories;
using Collectbl.WebApi.Features.Values.Services;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Items.Services;

/// <summary>
/// The collection: what's on the shelf and the wishlist, what it's worth, adding and changing things.
/// </summary>
internal interface IItemService
{
    /// <summary>Every item of an account.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The items.</returns>
    Task<ServiceApiResponse<CollectionDTO>> ListAsync(string? userId);

    /// <summary>The home page.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The value, the chart and what stands out.</returns>
    Task<ServiceApiResponse<HomeDTO>> HomeAsync(string? userId);

    /// <summary>One item's page (checks eBay in the background when the price is old).</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The item, its price history and listings.</returns>
    Task<ServiceApiResponse<ItemDetailDTO>> DetailAsync(string? userId, long itemId);

    /// <summary>Adds an item or changes one (a new product is priced at once).</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item.</returns>
    Task<ServiceApiResponse<ItemDTO>> SaveAsync(ItemSaveRequest item);

    /// <summary>Sets what a copy has.</summary>
    /// <param name="item">The parts.</param>
    /// <returns>The item, with its new value.</returns>
    Task<ServiceApiResponse<ItemDTO>> PartsAsync(ItemPartsRequest item);

    /// <summary>Takes an item away.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The item's id.</returns>
    Task<ServiceApiResponse<string>> DeleteAsync(string? userId, long itemId);

    /// <summary>Checks an item's price on eBay now (with new search words, when asked).</summary>
    /// <param name="item">The item and the words.</param>
    /// <returns>The item's page.</returns>
    Task<ServiceApiResponse<ItemDetailDTO>> PriceAsync(ItemPriceRequest item);

    /// <summary>
    /// Checks every product of an account on eBay now, in the background, whatever its last check.
    /// </summary>
    /// <param name="item">The account.</param>
    /// <returns>How many products are being checked.</returns>
    Task<ServiceApiResponse<ItemCheckDTO>> CheckAllAsync(ItemCheckRequest item);

    /// <summary>
    /// Says whether a listing is the same thing as an item, and works the price out again from the listings kept.
    /// </summary>
    /// <param name="item">The listing and what it is.</param>
    /// <returns>The item's page.</returns>
    Task<ServiceApiResponse<ItemDetailDTO>> ListingAsync(ItemListingRequest item);

    /// <summary>The listings the guide isn't sure of, the ones that change a value the most first.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The questions.</returns>
    Task<ServiceApiResponse<QuestionsDTO>> QuestionsAsync(string? userId);
}

/// <summary>
/// The collection, over the items and the price guide.
/// </summary>
/// <param name="itemRepository">Items and products.</param>
/// <param name="priceRepository">The price guide.</param>
/// <param name="valueRepository">Each day's value.</param>
/// <param name="priceService">Checks eBay.</param>
/// <param name="valueService">Keeps today's value.</param>
/// <param name="days">Today, locally.</param>
/// <param name="options">The settings (the eBay sites).</param>
/// <param name="globalizationHelper">Messages.</param>
/// <param name="logger">Logger.</param>
internal sealed class ItemService(
    IItemRepository itemRepository,
    IPriceRepository priceRepository,
    IValueRepository valueRepository,
    PriceService priceService,
    ValueService valueService,
    LocalDays days,
    IOptions<CollectblOptions> options,
    IGlobalizationHelper globalizationHelper,
    ILogger<ItemService> logger) : IItemService
{
    /// <summary>How far back the trend arrows compare.</summary>
    internal const int TrendDays = 30;

    // The most Check asks at once.
    private const int MaxQuestions = 12;

    private const string FieldName = "Name";
    private const string FieldPlatform = "Platform";
    private const string FieldKind = "Kind";
    private const string FieldStatus = "Status";
    private const string FieldRegion = "Region";
    private const string FieldCondition = "Condition";
    private const string FieldVariant = "Variant";
    private const string FieldPaidPrice = "PaidPrice";
    private const string FieldPaidOn = "PaidOn";
    private const string FieldBoughtFrom = "BoughtFrom";
    private const string FieldLocation = "Location";
    private const string FieldNotes = "Notes";
    private const string FieldManualValue = "ManualValue";
    private const string FieldTargetPrice = "TargetPrice";
    private const string FieldSearchQuery = "SearchQuery";
    private const string FieldIdentifier = "Identifier";

    // Items whose price is being checked in the background right now (opening a page with an old price).
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, byte> Checking = new();

    // Accounts whose every price is being checked right now (Settings → Check every price now).
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, byte> CheckingAll = new();

    /// <inheritdoc />
    public async Task<ServiceApiResponse<CollectionDTO>> ListAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return await NoAccountAsync<CollectionDTO>(userId);
        }

        var rows = await itemRepository.ListAsync(id, days.Today.AddDays(-TrendDays));
        return ServiceApiResponse<CollectionDTO>.Success(new CollectionDTO
        {
            Items = [.. rows.Select(ItemRules.ToDTO)],
            PricesEnabled = priceService.Enabled,
        });
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<HomeDTO>> HomeAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return await NoAccountAsync<HomeDTO>(userId);
        }

        var today = days.Today;
        var items = (await itemRepository.ListAsync(id, today.AddDays(-TrendDays))).Select(ItemRules.ToDTO).ToList();
        var home = ItemRules.Home(items);
        home.PricesEnabled = priceService.Enabled;

        var history = await valueRepository.HistoryAsync(id, today.AddYears(-5));
        home.Points = [.. history
            .Where(row => DateOnly.FromDateTime(row.Day) < today)
            .Select(static row => new ValuePointDTO { Day = DateOnly.FromDateTime(row.Day), Value = row.Value, Paid = row.Paid })];

        // Today is always the value as it is now, whatever was kept earlier today.
        if (home.Items > 0 || home.Points.Count > 0)
        {
            home.Points.Add(new ValuePointDTO { Day = today, Value = home.Value, Paid = home.Paid });
        }

        return ServiceApiResponse<HomeDTO>.Success(home);
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemDetailDTO>> DetailAsync(string? userId, long itemId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return await NoAccountAsync<ItemDetailDTO>(userId);
        }

        var row = await itemRepository.GetAsync(id, itemId, days.Today.AddDays(-TrendDays));
        if (row is null)
        {
            return await ItemNotFoundAsync<ItemDetailDTO>();
        }

        var detail = await DetailAsync(row);

        // An old price is checked again in the background: the page shows what's there and says it's checking.
        if (priceService.Enabled && IsStale(row) && Checking.TryAdd(row.ProductID, 0))
        {
            detail.Checking = true;
            _ = Task.Run(async () =>
            {
                try
                {
                    await priceService.RefreshIfStaleAsync(row.ProductID);
                    await valueService.SnapshotAsync(id);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "The background price check of product {ProductId} failed", row.ProductID);
                }
                finally
                {
                    Checking.TryRemove(row.ProductID, out _);
                }
            });
        }
        else if (Checking.ContainsKey(row.ProductID))
        {
            detail.Checking = true;
        }

        return ServiceApiResponse<ItemDetailDTO>.Success(detail);
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemDTO>> SaveAsync(ItemSaveRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return await NoAccountAsync<ItemDTO>(item.UserId);
        }

        var errors = await ValidateAsync(item);
        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<ItemDTO>()).AddErrorRange(errors);
        }

        var name = ItemRules.Clean(item.Name)!;
        var variant = ItemRules.Clean(item.Variant);
        var platformKey = Platforms.Get(item.PlatformKey).Key;
        var igdbId = item.Kind == ItemKind.Game ? item.IgdbId : null;
        var productId = await itemRepository.UpsertProductAsync(new ProductSave(
            ItemRules.ProductKey(item.Kind, igdbId, name, platformKey, item.Region, variant),
            (byte)item.Kind,
            igdbId,
            name,
            platformKey,
            (byte)item.Region,
            variant,
            ItemRules.Clean(item.CoverImageId),
            item.Year is >= 1950 and <= 2100 ? (short)item.Year.Value : null));

        var sealedCopy = item.IsSealed;
        var itemId = await itemRepository.SaveAsync(new ItemSave(
            id,
            item.ItemId,
            productId,
            (byte)item.Status,
            sealedCopy || item.HasItem,
            sealedCopy || item.HasBox,
            sealedCopy || item.HasManual,
            item.HasExtras,
            sealedCopy,
            item.Condition is { } condition ? (byte)condition : null,
            item.PaidPrice,
            item.PaidOn,
            ItemRules.Clean(item.BoughtFrom),
            ItemRules.Clean(item.Location),
            ItemRules.Clean(item.Notes),
            item.ManualValue,
            item.TargetPrice));
        if (itemId == 0)
        {
            return await ItemNotFoundAsync<ItemDTO>();
        }

        // A product nobody had priced yet gets its price now, so the new item shows a value at once.
        var product = await priceRepository.GetAsync(productId);
        if (priceService.Enabled && product is { CheckedAt: null })
        {
            await priceService.RefreshAsync(productId);
        }

        await valueService.SnapshotAsync(id);
        var row = await itemRepository.GetAsync(id, itemId, days.Today.AddDays(-TrendDays));
        return row is null ? await ItemNotFoundAsync<ItemDTO>() : ServiceApiResponse<ItemDTO>.Success(ItemRules.ToDTO(row));
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemDTO>> PartsAsync(ItemPartsRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return await NoAccountAsync<ItemDTO>(item.UserId);
        }

        // Sealed means it has everything.
        var done = await itemRepository.PartsAsync(
            id,
            item.ItemId,
            item.IsSealed || item.HasItem,
            item.IsSealed || item.HasBox,
            item.IsSealed || item.HasManual,
            item.HasExtras,
            item.IsSealed);
        if (!done)
        {
            return await ItemNotFoundAsync<ItemDTO>();
        }

        await valueService.SnapshotAsync(id);
        var row = await itemRepository.GetAsync(id, item.ItemId, days.Today.AddDays(-TrendDays));
        return row is null ? await ItemNotFoundAsync<ItemDTO>() : ServiceApiResponse<ItemDTO>.Success(ItemRules.ToDTO(row));
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<string>> DeleteAsync(string? userId, long itemId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return await NoAccountAsync<string>(userId);
        }

        if (!await itemRepository.DeleteAsync(id, itemId))
        {
            return await ItemNotFoundAsync<string>();
        }

        await valueService.SnapshotAsync(id);
        return ServiceApiResponse<string>.Success(itemId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemCheckDTO>> CheckAllAsync(ItemCheckRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return await NoAccountAsync<ItemCheckDTO>(item.UserId);
        }

        if (!priceService.Enabled)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesOff));
            return ServiceApiResponse<ItemCheckDTO>.ValidationProblems(message).AddError(string.Empty, message);
        }

        var products = (await itemRepository.ListAsync(id, days.Today)).Select(static r => r.ProductID).Distinct().ToList();
        if (products.Count == 0 || !CheckingAll.TryAdd(id, 0))
        {
            return ServiceApiResponse<ItemCheckDTO>.Success(new ItemCheckDTO { AlreadyRunning = products.Count > 0 });
        }

        _ = Task.Run(async () =>
        {
            int done = 0, failed = 0;
            try
            {
                foreach (var productId in products)
                {
                    if (!Checking.TryAdd(productId, 0))
                    {
                        continue;   // already being checked (its page was opened)
                    }

                    try
                    {
                        var problem = await priceService.RefreshAsync(productId);
                        done++;
                        if (problem is not null)
                        {
                            failed++;
                            if (problem.Contains("daily limit", StringComparison.OrdinalIgnoreCase))
                            {
                                break;
                            }
                        }
                    }
                    finally
                    {
                        Checking.TryRemove(productId, out _);
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(200));
                }

                await valueService.SnapshotAsync(id);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Checking every price of an account stopped after {Done}", done);
            }
            finally
            {
                CheckingAll.TryRemove(id, out _);
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Checked every price of an account: {Done} products, {Failed} failed", done, failed);
                }
            }
        });

        return ServiceApiResponse<ItemCheckDTO>.Success(new ItemCheckDTO { Products = products.Count });
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemDetailDTO>> PriceAsync(ItemPriceRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return await NoAccountAsync<ItemDetailDTO>(item.UserId);
        }

        var row = await itemRepository.GetAsync(id, item.ItemId, days.Today.AddDays(-TrendDays));
        if (row is null)
        {
            return await ItemNotFoundAsync<ItemDetailDTO>();
        }

        if (item.SetQuery)
        {
            var query = ItemRules.Clean(item.Query);
            if (query is { Length: > 200 })
            {
                var error = await globalizationHelper.ValidationErrorAsync(FieldSearchQuery, nameof(TranslationKeys.TooLong), 200);
                return ServiceApiResponse<ItemDetailDTO>.ValidationProblems(error.Message).AddError(FieldSearchQuery, error.Message);
            }

            await priceRepository.SetQueryAsync(row.ProductID, query);
        }

        if (!priceService.Enabled)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesOff));
            return ServiceApiResponse<ItemDetailDTO>.ValidationProblems(message).AddError(string.Empty, message);
        }

        var problem = await priceService.RefreshAsync(row.ProductID);
        if (problem is not null)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesUnreachable), problem);
            return ServiceApiResponse<ItemDetailDTO>.ValidationProblems(message).AddError(string.Empty, message);
        }

        await valueService.SnapshotAsync(id);
        row = await itemRepository.GetAsync(id, item.ItemId, days.Today.AddDays(-TrendDays));
        return row is null ? await ItemNotFoundAsync<ItemDetailDTO>() : ServiceApiResponse<ItemDetailDTO>.Success(await DetailAsync(row));
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ItemDetailDTO>> ListingAsync(ItemListingRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var id))
        {
            return await NoAccountAsync<ItemDetailDTO>(item.UserId);
        }

        var row = await itemRepository.GetAsync(id, item.ItemId, days.Today.AddDays(-TrendDays));
        if (row is null)
        {
            return await ItemNotFoundAsync<ItemDetailDTO>();
        }

        if (!Enum.IsDefined(item.Verdict)
            || item.ListingId is not { Length: > 0 and <= 60 } listingId
            || !await priceRepository.VerdictAsync(row.ProductID, listingId, (byte)item.Verdict))
        {
            return ServiceApiResponse<ItemDetailDTO>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.ListingNotFound)));
        }

        await priceService.RecountAsync(row.ProductID);
        await valueService.SnapshotAsync(id);
        row = await itemRepository.GetAsync(id, item.ItemId, days.Today.AddDays(-TrendDays));
        return row is null ? await ItemNotFoundAsync<ItemDetailDTO>() : ServiceApiResponse<ItemDetailDTO>.Success(await DetailAsync(row));
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<QuestionsDTO>> QuestionsAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return await NoAccountAsync<QuestionsDTO>(userId);
        }

        var items = (await itemRepository.ListAsync(id, days.Today)).Where(static r => r.Status is (byte)ItemStatus.Owned or (byte)ItemStatus.Wishlist).ToList();
        var all = ItemRules.Questions(items, await priceRepository.QuestionsAsync(id), DateTime.UtcNow);
        return ServiceApiResponse<QuestionsDTO>.Success(new QuestionsDTO { Questions = [.. all.Take(MaxQuestions)], More = Math.Max(0, all.Count - MaxQuestions) });
    }

    private bool IsStale(ItemRow row) =>
        row.CheckedAt is not { } at || DateTime.UtcNow - at > TimeSpan.FromHours(Math.Max(1, options.Value.PriceRefreshHours));

    private async Task<ItemDetailDTO> DetailAsync(ItemRow row)
    {
        var history = await priceRepository.HistoryAsync(row.ProductID, days.Today.AddYears(-1));
        var kind = (ItemKind)row.Kind;
        var custom = !string.IsNullOrWhiteSpace(row.SearchQuery);
        return new ItemDetailDTO
        {
            Item = ItemRules.ToDTO(row),
            History = [.. history.Select(static d => new PriceDayDTO { Day = DateOnly.FromDateTime(d.Day), Loose = d.Loose, Complete = d.Complete, Sealed = d.Sealed })],
            Listings = await ListingsAsync(row),
            Query = custom ? row.SearchQuery!.Trim() : PriceService.DefaultQuery(kind, row.Name, row.PlatformKey, row.Variant),
            CustomQuery = custom,
            Sites = [.. options.Value.Marketplaces],
            PricesEnabled = priceService.Enabled,
        };
    }

    // The listings kept, with what was done with each. A guide from before they were kept has only the ones it counted.
    private async Task<List<ListingDTO>> ListingsAsync(ItemRow row)
    {
        var now = DateTime.UtcNow;
        var kept = (await priceRepository.ListingsAsync(row.ProductID)).Where(l => l.GoneAt is null || PriceService.IsSold(l, now)).ToList();
        return kept.Count > 0
            ? [.. kept.Select(ItemRules.ToListing)]
            : [.. PriceService.ReadListings(row.Listings).Select(static l => new ListingDTO { Title = l.Title, Price = l.Price, Tier = l.Tier, Url = l.Url })];
    }

    private async Task<List<ApiValidationError>> ValidateAsync(ItemSaveRequest item)
    {
        var errors = new List<ApiValidationError>();
        var name = ItemRules.Clean(item.Name);
        if (name is null)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldName, nameof(TranslationKeys.RequiredField)));
        }
        else if (name.Length > 300)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldName, nameof(TranslationKeys.TooLong), 300));
        }

        if (!Platforms.IsKnown(item.PlatformKey))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldPlatform, nameof(TranslationKeys.PlatformUnknown)));
        }

        if (!Enum.IsDefined(item.Kind))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldKind, nameof(TranslationKeys.RequiredField)));
        }

        if (!Enum.IsDefined(item.Status))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldStatus, nameof(TranslationKeys.RequiredField)));
        }

        if (!Enum.IsDefined(item.Region))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldRegion, nameof(TranslationKeys.RequiredField)));
        }

        if (item.Condition is { } condition && !Enum.IsDefined(condition))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldCondition, nameof(TranslationKeys.OutOfRange), 1, 5));
        }

        foreach (var (field, price) in new[] { (FieldPaidPrice, item.PaidPrice), (FieldManualValue, item.ManualValue), (FieldTargetPrice, item.TargetPrice) })
        {
            if (!ItemRules.IsPrice(price))
            {
                errors.Add(await globalizationHelper.ValidationErrorAsync(field, nameof(TranslationKeys.PriceInvalid)));
            }
        }

        if (item.PaidOn is { } on && on > days.Today)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync(FieldPaidOn, nameof(TranslationKeys.DayInFuture)));
        }

        foreach (var (field, text, length) in new[]
        {
            (FieldVariant, item.Variant, 80),
            (FieldBoughtFrom, item.BoughtFrom, 80),
            (FieldLocation, item.Location, 80),
            (FieldNotes, item.Notes, 1000),
        })
        {
            if (ItemRules.Clean(text) is { } value && value.Length > length)
            {
                errors.Add(await globalizationHelper.ValidationErrorAsync(field, nameof(TranslationKeys.TooLong), length));
            }
        }

        return errors;
    }

    private async Task<ServiceApiResponse<T>> NoAccountAsync<T>(string? userId) =>
        ServiceApiResponse<T>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.NoRecordsFound), userId ?? FieldIdentifier));

    private async Task<ServiceApiResponse<T>> ItemNotFoundAsync<T>() =>
        ServiceApiResponse<T>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.ItemNotFound)));

    private async Task<ServiceApiResponse<T>> ValidationProblemsAsync<T>() =>
        ServiceApiResponse<T>.ValidationProblems(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.ValidationProblems)));
}
