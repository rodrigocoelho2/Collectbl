using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Catalog;

/// <summary>
/// The IGDB catalog (https://api-docs.igdb.com). IGDB is used through a Twitch application: its Client ID and Secret
/// buy an app access token (client credentials), kept here and renewed before it runs out. IGDB allows four calls a
/// second, far more than a household's searches.
/// Images are not stored: the database keeps IGDB's image ids and the browser loads them from images.igdb.com.
/// </summary>
/// <param name="httpClientFactory">Creates the HTTP client.</param>
/// <param name="options">The Twitch credentials and addresses.</param>
/// <param name="timeProvider">The clock (token expiry).</param>
/// <param name="logger">Logger.</param>
internal sealed class IgdbCatalog(
    IHttpClientFactory httpClientFactory,
    IOptions<CollectblOptions> options,
    TimeProvider timeProvider,
    ILogger<IgdbCatalog> logger) : IGameCatalog
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "igdb";

    private const string Fields = "name,cover.image_id,first_release_date,platforms";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // IGDB takes 4 requests a second for each Client ID: one every 260 ms, for the whole process.
    private static readonly SemaphoreSlim PaceGate = new(1, 1);
    private static readonly TimeSpan PaceGap = TimeSpan.FromMilliseconds(260);
    private static long _nextSlot;
    private const int BusyRetries = 3;

    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _token;
    private DateTimeOffset _tokenExpiresAt;

    /// <inheritdoc />
    public CatalogSource Source => CatalogSource.Igdb;

    /// <inheritdoc />
    public async Task<List<CatalogGame>> SearchAsync(string query, string? platformKey, int take, CancellationToken cancellationToken = default)
    {
        // Only games on a platform Collectbl knows (the physical ones), or on the one picked.
        var ids = Platforms.IsKnown(platformKey) && platformKey != Platforms.OtherKey
            ? Platforms.Get(platformKey).IgdbIds
            : Platforms.All.SelectMany(static p => p.IgdbIds).ToList();
        var where = ids.Count == 0 ? string.Empty : $" where platforms = ({string.Join(",", ids.Select(static id => id.ToString(CultureInfo.InvariantCulture)))});";
        var body = $"search \"{Escape(query)}\"; fields {Fields};{where} limit {Math.Clamp(take, 1, 50).ToString(CultureInfo.InvariantCulture)};";
        var games = await QueryAsync<IgdbGame>("games", body, cancellationToken);
        return [.. games.Select(Map)];
    }

    /// <inheritdoc />
    public async Task<CatalogGame?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var body = $"fields {Fields}; where id = {id.ToString(CultureInfo.InvariantCulture)}; limit 1;";
        var games = await QueryAsync<IgdbGame>("games", body, cancellationToken);
        return games.Count == 0 ? null : Map(games[0]);
    }

    /// <summary>
    /// Maps IGDB's game to the catalog's.
    /// </summary>
    /// <param name="game">IGDB's game.</param>
    /// <returns>The catalog game.</returns>
    internal static CatalogGame Map(IgdbGame game) => new()
    {
        Id = game.Id,
        Name = string.IsNullOrWhiteSpace(game.Name) ? "Untitled" : game.Name.Trim(),
        CoverImageId = string.IsNullOrWhiteSpace(game.Cover?.ImageId) ? null : game.Cover.ImageId,
        Year = game.FirstReleaseDate is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds).Year : null,
        Platforms = [.. (game.Platforms ?? [])
            .Select(Collectbl.Library.Platforms.Platforms.FromIgdb)
            .OfType<Platform>()
            .OrderBy(static p => Collectbl.Library.Platforms.Platforms.All.ToList().IndexOf(p))
            .Select(static p => p.Key)
            .Distinct()],
    };

    // Quotes and backslashes would end IGDB's search string early.
    private static string Escape(string text) => text.Replace("\\", " ", StringComparison.Ordinal).Replace("\"", " ", StringComparison.Ordinal).Trim();

    private async Task<List<T>> QueryAsync<T>(string endpoint, string body, CancellationToken cancellationToken)
    {
        var newToken = false;
        var busy = 0;
        while (true)
        {
            var token = await TokenAsync(forceNew: newToken, cancellationToken);
            await PaceAsync(cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(options.Value.IgdbUrl), endpoint))
            {
                Content = new StringContent(body, Encoding.UTF8, "text/plain"),
            };
            request.Headers.Add("Client-ID", options.Value.IgdbClientId);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            HttpResponseMessage response;
            try
            {
                response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                throw new CatalogUnavailableException(exception.Message, exception);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized && !newToken)
                {
                    newToken = true;   // the token was revoked or expired early: get a new one and try once more
                    continue;
                }

                if (response.StatusCode == HttpStatusCode.TooManyRequests && busy < BusyRetries)
                {
                    // Over the 4 a second (another app on the same Client ID, say): wait a little and try again.
                    busy++;
                    var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMilliseconds(500 * busy);
                    await Task.Delay(wait > TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : wait, cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var text = await response.Content.ReadAsStringAsync(cancellationToken);
                    logger.LogWarning("IGDB answered {Status}: {Body}", (int)response.StatusCode, text.Length > 300 ? text[..300] : text);
                    throw new CatalogUnavailableException($"IGDB answered {(int)response.StatusCode}");
                }

                return await response.Content.ReadFromJsonAsync<List<T>>(JsonOptions, cancellationToken) ?? [];
            }
        }

    }

    // Waits for this request's turn, so the whole process stays under IGDB's 4 requests a second.
    private static async Task PaceAsync(CancellationToken cancellationToken)
    {
        await PaceGate.WaitAsync(cancellationToken);
        try
        {
            var now = Environment.TickCount64;
            var next = Interlocked.Read(ref _nextSlot);
            if (next > now)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(next - now), cancellationToken);
                now = next;
            }

            Interlocked.Exchange(ref _nextSlot, now + (long)PaceGap.TotalMilliseconds);
        }
        finally
        {
            PaceGate.Release();
        }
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
            var url = $"{settings.TwitchTokenUrl}?client_id={Uri.EscapeDataString(settings.IgdbClientId)}"
                      + $"&client_secret={Uri.EscapeDataString(settings.IgdbClientSecret)}&grant_type=client_credentials";
            HttpResponseMessage response;
            try
            {
                response = await httpClientFactory.CreateClient(HttpClientName).PostAsync(url, null, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                throw new CatalogUnavailableException(exception.Message, exception);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Twitch refused the IGDB credentials ({Status})", (int)response.StatusCode);
                    throw new CatalogUnavailableException("Twitch refused the Client ID / Secret");
                }

                var answer = await response.Content.ReadFromJsonAsync<TwitchToken>(JsonOptions, cancellationToken);
                if (string.IsNullOrEmpty(answer?.AccessToken))
                {
                    throw new CatalogUnavailableException("Twitch sent no token");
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

    private sealed class TwitchToken
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_in")]
        public long ExpiresIn { get; set; }
    }
}

/// <summary>A game as IGDB sends it (only the fields Collectbl asks for).</summary>
internal sealed class IgdbGame
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("first_release_date")]
    public long? FirstReleaseDate { get; set; }

    [JsonPropertyName("cover")]
    public IgdbImage? Cover { get; set; }

    [JsonPropertyName("platforms")]
    public List<int>? Platforms { get; set; }
}

/// <summary>An IGDB image (a cover).</summary>
internal sealed class IgdbImage
{
    [JsonPropertyName("image_id")]
    public string? ImageId { get; set; }
}
