using System.Text.Json;
using System.Text.Json.Serialization;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Prices.Models.Entities;
using Collectbl.WebApi.Features.Prices.Repositories;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Prices.Services;

/// <summary>
/// The price guide: searches eBay for a product on every site set (EBAY_ES and EBAY_IE by default), lets
/// <see cref="PriceEstimator"/> turn the listings into the loose, complete and sealed prices, and keeps them with the
/// day's history. A product is checked when it's added, when someone asks (the item page), and once a day by the job.
/// </summary>
/// <param name="ebay">eBay's Browse API.</param>
/// <param name="priceRepository">The guide in the database.</param>
/// <param name="options">The keyset, the sites, the categories.</param>
/// <param name="days">Today, locally.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">Logger.</param>
internal sealed class PriceService(
    EbayClient ebay,
    IPriceRepository priceRepository,
    IOptions<CollectblOptions> options,
    LocalDays days,
    TimeProvider timeProvider,
    ILogger<PriceService> logger)
{
    /// <summary>The currency the guide keeps.</summary>
    public const string Currency = "EUR";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    /// <summary>Gets a value indicating whether the guide is on (an eBay keyset is set).</summary>
    public bool Enabled => options.Value.HasEbay;

    /// <summary>
    /// The words searched for a product when nobody typed any: its name's first words (before a colon) and, in eBay's
    /// "any of" brackets, how listings name its platform: "pokemon yellow (game boy, gameboy, gb)". A console is its
    /// platform's name and its edition or colour.
    /// </summary>
    /// <param name="kind">What it is.</param>
    /// <param name="name">Its name.</param>
    /// <param name="platformKey">Its platform.</param>
    /// <param name="variant">Its edition or colour.</param>
    /// <returns>The words.</returns>
    public static string DefaultQuery(ItemKind kind, string name, string platformKey, string? variant)
    {
        var platform = Platforms.Get(platformKey);
        if (kind == ItemKind.Console)
        {
            var console = string.IsNullOrWhiteSpace(platform.Search) ? ListingText.SearchWords(name) : platform.Search;
            return string.IsNullOrWhiteSpace(variant) ? console : $"{console} {ListingText.SearchWords(variant)}";
        }

        var words = ListingText.SearchWords(string.IsNullOrWhiteSpace(variant) ? name : $"{name} {variant}");
        return platform.Words.Count == 0 ? words : $"{words} ({string.Join(", ", platform.Words.Take(3))})";
    }

    /// <summary>
    /// The words to search when eBay doesn't understand the brackets: without them.
    /// </summary>
    /// <param name="query">The words with brackets.</param>
    /// <returns>The words without the bracketed part.</returns>
    public static string WithoutAlternatives(string query)
    {
        var open = query.IndexOf('(', StringComparison.Ordinal);
        return open < 0 ? query : query[..open].Trim();
    }

    /// <summary>
    /// Checks one product now.
    /// </summary>
    /// <param name="productId">The product.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>Null when it worked, else what went wrong.</returns>
    public async Task<string?> RefreshAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await priceRepository.GetAsync(productId);
        return product is null ? "There's no such product." : await RefreshAsync(product, cancellationToken);
    }

    /// <summary>
    /// Checks a product only when it wasn't checked for a while (opening its page).
    /// </summary>
    /// <param name="productId">The product.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>True when it was checked now.</returns>
    public async Task<bool> RefreshIfStaleAsync(int productId, CancellationToken cancellationToken = default)
    {
        if (!Enabled)
        {
            return false;
        }

        var product = await priceRepository.GetAsync(productId);
        if (product is null || (product.CheckedAt is { } at && timeProvider.GetUtcNow().UtcDateTime - at < TimeSpan.FromHours(Math.Max(1, options.Value.PriceRefreshHours))))
        {
            return false;
        }

        await RefreshAsync(product, cancellationToken);
        return true;
    }

    /// <summary>
    /// Checks the products that are due (the daily job): the ones never checked, then the oldest, at most
    /// Collectbl:PriceBatch. Stops early when eBay's daily limit is reached.
    /// </summary>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>How many were checked, and how many failed.</returns>
    public async Task<(int Checked, int Failed)> RefreshDueAsync(CancellationToken cancellationToken = default)
    {
        if (!Enabled)
        {
            return (0, 0);
        }

        var settings = options.Value;
        var before = timeProvider.GetUtcNow().UtcDateTime - TimeSpan.FromHours(Math.Max(1, settings.PriceRefreshHours));
        var targets = await priceRepository.TargetsAsync(before, Math.Clamp(settings.PriceBatch, 1, 2000));
        int done = 0, failed = 0;
        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var problem = await RefreshAsync(target, cancellationToken);
            done++;
            if (problem is not null)
            {
                failed++;
                if (problem.Contains("daily limit", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning("eBay's daily limit is reached: the price check stops here ({Done} of {Total})", done, targets.Count);
                    break;
                }
            }

            // Gentle with eBay: about five searches a second at most.
            await Task.Delay(TimeSpan.FromMilliseconds(200), timeProvider, cancellationToken);
        }

        return (done, failed);
    }

    /// <summary>
    /// The listings a stored guide was worked out from.
    /// </summary>
    /// <param name="json">The stored JSON.</param>
    /// <returns>The listings (none when there are none or the JSON is broken).</returns>
    public static List<UsedListing> ReadListings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<UsedListing>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private async Task<string?> RefreshAsync(PriceTargetRow product, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var kind = (ItemKind)product.Kind;
        var custom = !string.IsNullOrWhiteSpace(product.SearchQuery);
        var query = custom ? product.SearchQuery!.Trim() : DefaultQuery(kind, product.Name, product.PlatformKey, product.Variant);
        var sites = settings.Marketplaces;
        var siteNames = string.Join(",", sites);
        if (siteNames.Length > 20)
        {
            siteNames = siteNames[..20];
        }

        if (!Enabled)
        {
            return "The price guide is off.";
        }

        var category = kind switch
        {
            ItemKind.Game => settings.EbayGameCategory,
            ItemKind.Console => settings.EbayConsoleCategory,
            _ => null,
        };

        var listings = new List<Listing>();
        string? problem = null;
        var worked = false;
        foreach (var site in sites)
        {
            try
            {
                var found = await SearchSiteAsync(site, query, category, cancellationToken);
                listings.AddRange(found);
                worked = true;
            }
            catch (PricesUnavailableException exception)
            {
                problem = exception.Message;
                if (exception.Message.Contains("daily limit", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }
        }

        if (!worked)
        {
            await priceRepository.SaveAsync(new PriceSave(product.ProductID, null, 0, null, 0, null, 0, Currency, siteNames, query, null, problem ?? "eBay didn't answer.", days.Today));
            return problem ?? "eBay didn't answer.";
        }

        var estimate = PriceEstimator.Estimate(
            new PricedProduct(kind, product.PlatformKey, (Region)product.Region, product.Name, product.Variant, WithoutAlternatives(query), custom),
            listings,
            Currency);

        await priceRepository.SaveAsync(new PriceSave(
            product.ProductID,
            estimate.Loose,
            estimate.LooseCount,
            estimate.Complete,
            estimate.CompleteCount,
            estimate.Sealed,
            estimate.SealedCount,
            Currency,
            siteNames,
            query,
            estimate.Used.Count == 0 ? null : JsonSerializer.Serialize(estimate.Used, JsonOptions),
            null,
            days.Today));

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Price guide: {Name} ({Platform}) from {Found} listings: loose {Loose}, complete {Complete}, sealed {Sealed}",
                product.Name, product.PlatformKey, listings.Count, estimate.Loose, estimate.Complete, estimate.Sealed);
        }

        return null;
    }

    // One site: in the category first; eBay's "any of" brackets dropped, then the category, when nothing comes back (or
    // when eBay refuses the search itself, e.g. a category that site doesn't have).
    private async Task<List<Listing>> SearchSiteAsync(string site, string query, string? category, CancellationToken cancellationToken)
    {
        var plain = WithoutAlternatives(query);
        var attempts = new List<(string Query, string? Category)> { (query, category) };
        if (plain != query && plain.Length > 0)
        {
            attempts.Add((plain, category));
        }

        if (category is not null)
        {
            attempts.Add((plain.Length > 0 ? plain : query, null));
        }

        foreach (var (words, inCategory) in attempts)
        {
            try
            {
                var found = await ebay.SearchAsync(site, words, inCategory, cancellationToken);
                if (found.Count > 0)
                {
                    return found;
                }
            }
            catch (PricesUnavailableException exception) when (exception.Status == System.Net.HttpStatusCode.BadRequest)
            {
                logger.LogInformation("eBay refused the search \"{Query}\" on {Site}: trying it plainer", words, site);
            }
        }

        return [];
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new JsonStringEnumConverter());
        return json;
    }
}
