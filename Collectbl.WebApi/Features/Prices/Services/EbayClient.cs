using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Prices.Services;

/// <summary>
/// Thrown when eBay can't be reached or refuses (network, keys, the daily limit); the message says why.
/// </summary>
/// <param name="message">What went wrong.</param>
/// <param name="inner">The cause.</param>
/// <param name="status">eBay's HTTP status, when eBay answered.</param>
internal sealed class PricesUnavailableException(string message, Exception? inner = null, HttpStatusCode? status = null) : Exception(message, inner)
{
    /// <summary>Gets eBay's HTTP status, when eBay answered (400: eBay didn't like the search itself).</summary>
    public HttpStatusCode? Status { get; } = status;
}

/// <summary>
/// eBay's Browse API (https://developer.ebay.com/api-docs/buy/browse/overview.html), read only: the listings for some
/// words on one eBay site. A free developer keyset (App ID + Cert ID) buys an application token (client credentials,
/// the public scope), kept here and renewed before it runs out. The default limit is 5,000 calls a day; Collectbl
/// makes one per product per site, once a day.
/// </summary>
/// <param name="httpClientFactory">Creates the HTTP client.</param>
/// <param name="options">The keyset and addresses.</param>
/// <param name="timeProvider">The clock (token expiry).</param>
/// <param name="logger">Logger.</param>
internal sealed class EbayClient(
    IHttpClientFactory httpClientFactory,
    IOptions<CollectblOptions> options,
    TimeProvider timeProvider,
    ILogger<EbayClient> logger)
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "ebay";

    /// <summary>The most listings one search returns (eBay's maximum).</summary>
    public const int PageSize = 200;

    /// <summary>The longest search eBay takes, in characters.</summary>
    public const int MaxQuery = 100;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _token;
    private DateTimeOffset _tokenExpiresAt;

    /// <summary>
    /// The fixed-price listings for some words, on one site.
    /// </summary>
    /// <param name="marketplace">The site (EBAY_ES…).</param>
    /// <param name="query">The words (eBay's syntax: "pokemon yellow (game boy, gameboy)").</param>
    /// <param name="categoryId">Keep to one category (null: any).</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The listings.</returns>
    public async Task<List<Listing>> SearchAsync(string marketplace, string query, string? categoryId, CancellationToken cancellationToken = default)
    {
        var path = $"buy/browse/v1/item_summary/search?q={Uri.EscapeDataString(Shorten(query))}&limit={PageSize.ToString(CultureInfo.InvariantCulture)}"
                   + "&filter=" + Uri.EscapeDataString("buyingOptions:{FIXED_PRICE}")
                   + (string.IsNullOrWhiteSpace(categoryId) ? string.Empty : $"&category_ids={Uri.EscapeDataString(categoryId)}");
        var page = await GetAsync<EbaySearchPage>(marketplace, path, cancellationToken);
        return [.. (page?.ItemSummaries ?? []).Select(Map).OfType<Listing>().Select(l => l with { Site = marketplace })];
    }

    /// <summary>
    /// The listings of a barcode (EAN / UPC), on one site.
    /// </summary>
    /// <param name="marketplace">The site.</param>
    /// <param name="gtin">The digits under the barcode.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The listings (their titles name the product).</returns>
    public async Task<List<Listing>> GtinAsync(string marketplace, string gtin, CancellationToken cancellationToken = default)
    {
        var page = await GetAsync<EbaySearchPage>(marketplace, $"buy/browse/v1/item_summary/search?gtin={Uri.EscapeDataString(gtin)}&limit=50", cancellationToken);
        return [.. (page?.ItemSummaries ?? []).Select(Map).OfType<Listing>().Select(l => l with { Site = marketplace })];
    }

    /// <summary>
    /// Whether a listing is still for sale. eBay answers 404 for one that ended, or says it's out of stock.
    /// </summary>
    /// <param name="marketplace">The site it was found on.</param>
    /// <param name="itemId">eBay's item id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>True or false; null when eBay didn't say.</returns>
    public async Task<bool?> IsForSaleAsync(string marketplace, string itemId, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = await GetAsync<EbayItem>(marketplace, "buy/browse/v1/item/" + Uri.EscapeDataString(itemId), cancellationToken);
            if (item is null)
            {
                return null;
            }

            var ended = item.ItemEndDate is { } end && end < timeProvider.GetUtcNow();
            var stock = item.EstimatedAvailabilities?.FirstOrDefault()?.EstimatedAvailabilityStatus;
            return !ended && stock != "OUT_OF_STOCK";
        }
        catch (PricesUnavailableException exception) when (exception.Status is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return false;
        }
        catch (PricesUnavailableException)
        {
            return null;
        }
    }

    /// <summary>
    /// eBay's listing as the price guide reads it: the price in the site's currency (eBay converts listings from other
    /// currencies and says so), or nothing when there's no price.
    /// </summary>
    /// <param name="item">eBay's listing.</param>
    /// <returns>The listing, or null.</returns>
    internal static Listing? Map(EbayItemSummary item)
    {
        if (string.IsNullOrWhiteSpace(item.ItemId) || string.IsNullOrWhiteSpace(item.Title) || item.Price is null
            || !decimal.TryParse(item.Price.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
        {
            return null;
        }

        int? condition = int.TryParse(item.ConditionId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
        return new Listing(item.ItemId, item.Title, price, item.Price.Currency ?? string.Empty, condition, item.ItemWebUrl);
    }

    /// <summary>
    /// A search eBay takes: at most <see cref="MaxQuery"/> characters, cut between words (an open bracket is dropped).
    /// </summary>
    /// <param name="query">The words.</param>
    /// <returns>The words, short enough.</returns>
    internal static string Shorten(string query)
    {
        var text = query.Trim();
        if (text.Length <= MaxQuery)
        {
            return text;
        }

        var cut = text[..MaxQuery];
        var space = cut.LastIndexOf(' ');
        cut = space > 0 ? cut[..space] : cut;
        var open = cut.IndexOf('(', StringComparison.Ordinal);
        return (open >= 0 && cut.IndexOf(')', StringComparison.Ordinal) < 0 ? cut[..open] : cut).Trim();
    }

    private async Task<T?> GetAsync<T>(string marketplace, string path, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var token = await TokenAsync(forceNew: attempt > 1, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(options.Value.EbayUrl), path));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("X-EBAY-C-MARKETPLACE-ID", marketplace);
            request.Headers.AcceptLanguage.ParseAdd("en-GB");

            HttpResponseMessage response;
            try
            {
                response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                throw new PricesUnavailableException(exception.Message, exception);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 1)
                {
                    continue;   // the token expired early: get a new one and try once more
                }

                if (response.StatusCode == HttpStatusCode.NoContent)
                {
                    return default;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var text = await response.Content.ReadAsStringAsync(cancellationToken);
                    logger.Log(response.StatusCode == HttpStatusCode.NotFound ? LogLevel.Debug : LogLevel.Warning, "eBay answered {Status} on {Site}: {Body}", (int)response.StatusCode, marketplace, text.Length > 300 ? text[..300] : text);
                    throw new PricesUnavailableException(
                        response.StatusCode == HttpStatusCode.TooManyRequests ? "eBay's daily limit is reached" : $"eBay answered {(int)response.StatusCode}",
                        null,
                        response.StatusCode);
                }

                return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            }
        }

        throw new PricesUnavailableException("eBay refused the token");
    }

    private async Task<string> TokenAsync(bool forceNew, CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            var now = timeProvider.GetUtcNow();
            if (!forceNew && _token is not null && now < _tokenExpiresAt - TimeSpan.FromMinutes(5))
            {
                return _token;
            }

            var settings = options.Value;
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(settings.EbayUrl), "identity/v1/oauth2/token"))
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["scope"] = "https://api.ebay.com/oauth/api_scope",
                }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.EbayClientId.Trim()}:{settings.EbayClientSecret.Trim()}")));

            HttpResponseMessage response;
            try
            {
                response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                throw new PricesUnavailableException(exception.Message, exception);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    // eBay says why: invalid_client (a wrong or not yet active keyset), unauthorized_client…
                    var why = string.Empty;
                    try
                    {
                        var error = await response.Content.ReadFromJsonAsync<EbayError>(JsonOptions, cancellationToken);
                        why = string.Join(": ", new[] { error?.Error, error?.ErrorDescription }.Where(static t => !string.IsNullOrWhiteSpace(t)));
                    }
                    catch (Exception exception) when (exception is JsonException or NotSupportedException or HttpRequestException)
                    {
                        why = string.Empty;
                    }

                    logger.LogWarning("eBay refused the keyset ({Status} {Why})", (int)response.StatusCode, why);
                    throw new PricesUnavailableException(why.Length > 0
                        ? $"eBay refused the App ID / Cert ID ({(int)response.StatusCode} {why})"
                        : $"eBay refused the App ID / Cert ID ({(int)response.StatusCode})");
                }

                var answer = await response.Content.ReadFromJsonAsync<EbayToken>(JsonOptions, cancellationToken);
                if (string.IsNullOrEmpty(answer?.AccessToken))
                {
                    throw new PricesUnavailableException("eBay sent no token");
                }

                _token = answer.AccessToken;
                _tokenExpiresAt = now + TimeSpan.FromSeconds(Math.Max(60, answer.ExpiresIn));
                return _token;
            }
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    private sealed class EbayToken
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_in")]
        public long ExpiresIn { get; set; }
    }

    private sealed class EbayError
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("error_description")]
        public string? ErrorDescription { get; set; }
    }
}

/// <summary>A page of eBay's search (only the fields Collectbl reads).</summary>
internal sealed class EbaySearchPage
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("itemSummaries")]
    public List<EbayItemSummary>? ItemSummaries { get; set; }
}

/// <summary>A listing as eBay's search sends it.</summary>
internal sealed class EbayItemSummary
{
    [JsonPropertyName("itemId")]
    public string? ItemId { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("price")]
    public EbayAmount? Price { get; set; }

    [JsonPropertyName("conditionId")]
    public string? ConditionId { get; set; }

    [JsonPropertyName("itemWebUrl")]
    public string? ItemWebUrl { get; set; }

    [JsonPropertyName("image")]
    public EbayImage? Image { get; set; }
}

/// <summary>One listing's page, as eBay sends it (only whether it's still for sale).</summary>
internal sealed class EbayItem
{
    [JsonPropertyName("itemEndDate")]
    public DateTimeOffset? ItemEndDate { get; set; }

    [JsonPropertyName("estimatedAvailabilities")]
    public List<EbayAvailability>? EstimatedAvailabilities { get; set; }
}

/// <summary>Whether a listing has any left.</summary>
internal sealed class EbayAvailability
{
    [JsonPropertyName("estimatedAvailabilityStatus")]
    public string? EstimatedAvailabilityStatus { get; set; }
}

/// <summary>An amount (eBay sends the value as text).</summary>
internal sealed class EbayAmount
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }
}

/// <summary>A listing's picture.</summary>
internal sealed class EbayImage
{
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }
}
