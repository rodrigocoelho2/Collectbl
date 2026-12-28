using Collectbl.Library.Enums;
using Collectbl.Library.Services;
using Collectbl.Library.Sets;
using Collectbl.WebApi.Extensions.Globalization;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Catalog;
using Collectbl.WebApi.Features.Items.Repositories;
using Collectbl.WebApi.Features.Items.Services;
using Collectbl.WebApi.Features.Prices.Services;
using Collectbl.WebApi.Features.Sets.Models.DTOs;
using Collectbl.WebApi.Features.Sets.Repositories;

namespace Collectbl.WebApi.Features.Sets.Services;

/// <summary>
/// The sets worth finishing: what's there, what's missing and what the rest costs.
/// </summary>
internal interface ISetService
{
    /// <summary>
    /// The sets an account has at least one game of. The covers and prices of the missing games are looked up in the
    /// background, about once a week each.
    /// </summary>
    /// <param name="userId">The account.</param>
    /// <returns>The sets.</returns>
    Task<ServiceApiResponse<SetsDTO>> ListAsync(string? userId);
}

/// <summary>
/// The sets, over the items, the catalog and the price guide.
/// </summary>
/// <param name="itemRepository">Items and products.</param>
/// <param name="setRepository">The products of the missing games.</param>
/// <param name="catalog">Covers and names.</param>
/// <param name="priceService">Prices.</param>
/// <param name="days">Today, locally.</param>
/// <param name="globalizationHelper">Messages.</param>
/// <param name="logger">Logger.</param>
internal sealed class SetService(
    IItemRepository itemRepository,
    ISetRepository setRepository,
    IGameCatalog catalog,
    PriceService priceService,
    LocalDays days,
    IGlobalizationHelper globalizationHelper,
    ILogger<SetService> logger) : ISetService
{
    // How old the price of a missing game may be, and how many are looked up in one go.
    private const int MaxDays = 7;
    private const int Batch = 60;

    // One look-up at a time for the whole house.
    private static int _running;

    /// <inheritdoc />
    public async Task<ServiceApiResponse<SetsDTO>> ListAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return ServiceApiResponse<SetsDTO>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.NoRecordsFound), userId ?? "Identifier"));
        }

        var items = (await itemRepository.ListAsync(id, days.Today)).Select(ItemRules.ToDTO).ToList();
        var products = await setRepository.ListAsync();
        var result = new SetsDTO { Sets = SetRules.Build(items, products) };
        if (priceService.Enabled)
        {
            var due = SetRules.Due(result.Sets, products, DateTime.UtcNow, MaxDays).Take(Batch).ToList();
            if (due.Count > 0 && Interlocked.CompareExchange(ref _running, 1, 0) == 0)
            {
                _ = Task.Run(() => LookUpAsync(due));
            }
        }

        result.Checking = Volatile.Read(ref _running) == 1;
        return ServiceApiResponse<SetsDTO>.Success(result);
    }

    private async Task LookUpAsync(IReadOnlyList<(SetEntry Entry, SetProductRow? Product)> due)
    {
        try
        {
            foreach (var (entry, known) in due)
            {
                var productId = known?.ProductID ?? await AddAsync(entry);
                var problem = await priceService.RefreshAsync(productId);
                if (problem?.Contains("daily limit", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(250));
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Looking up the missing games of the sets stopped");
        }
        finally
        {
            Interlocked.Exchange(ref _running, 0);
        }
    }

    // The product of a missing game: the same one it gets when someone adds it from the catalog.
    private async Task<int> AddAsync(SetEntry entry)
    {
        CatalogGame? game = null;
        try
        {
            var set = new GameSet(entry.Key, entry.Name, [entry]);
            game = (await catalog.SearchAsync(entry.Name.Replace(" Version", string.Empty, StringComparison.Ordinal), entry.PlatformKey, 20))
                .Where(g => GameSets.Match(set, entry.PlatformKey, g.Name) is not null)
                .MinBy(static g => g.Name.Length);
        }
        catch (CatalogUnavailableException exception)
        {
            logger.LogInformation("No cover for {Name}: {Problem}", entry.Name, exception.Message);
        }

        var name = game?.Name ?? entry.Name;
        var productId = await itemRepository.UpsertProductAsync(new ProductSave(
            ItemRules.ProductKey(ItemKind.Game, game?.Id, name, entry.PlatformKey, Region.Pal, null),
            (byte)ItemKind.Game,
            game?.Id,
            name,
            entry.PlatformKey,
            (byte)Region.Pal,
            null,
            game?.CoverImageId,
            game?.Year is >= 1950 and <= 2100 ? (short)game.Year.Value : null));

        // Without the catalog the product is only a stand-in: it isn't kept, so the cover is looked for again.
        if (game is not null || catalog.Source == CatalogSource.None)
        {
            await setRepository.SaveAsync(entry.Key, productId);
        }

        return productId;
    }
}
