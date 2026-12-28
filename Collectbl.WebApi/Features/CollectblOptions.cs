namespace Collectbl.WebApi.Features;

/// <summary>
/// Module options, bound from the "Collectbl" configuration section (in Docker: Collectbl__ApiKey, Collectbl__EbayClientId…).
/// </summary>
public sealed class CollectblOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Collectbl";

    /// <summary>Gets or sets the key the Website must send in the x-api-key header. Never commit a real value.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Client ID of a Twitch application (https://dev.twitch.tv/console), which is how IGDB is used.
    /// Empty (with the secret): no catalog, everything is added by hand (name and platform).
    /// </summary>
    public string IgdbClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the Client Secret of that Twitch application. Never commit a real value.</summary>
    public string IgdbClientSecret { get; set; } = string.Empty;

    /// <summary>Gets or sets the IGDB API address.</summary>
    public string IgdbUrl { get; set; } = "https://api.igdb.com/v4/";

    /// <summary>Gets or sets the Twitch address that hands out the IGDB access tokens.</summary>
    public string TwitchTokenUrl { get; set; } = "https://id.twitch.tv/oauth2/token";

    /// <summary>
    /// Gets or sets the App ID (Client ID) of an eBay developer keyset (https://developer.ebay.com, free), for the price
    /// guide. Empty (with the Cert ID): no prices, only the values typed by hand. Never commit a real value.
    /// </summary>
    public string EbayClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the Cert ID (Client Secret) of that keyset. Never commit a real value.</summary>
    public string EbayClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the eBay sites the listings are read from, comma separated (EBAY_ES, EBAY_IE, EBAY_DE, EBAY_FR,
    /// EBAY_IT, EBAY_GB…). Prices are kept in euros, so the first should be a euro site.
    /// </summary>
    public string EbayMarketplaces { get; set; } = "EBAY_ES,EBAY_IE";

    /// <summary>Gets or sets the eBay API address.</summary>
    public string EbayUrl { get; set; } = "https://api.ebay.com/";

    /// <summary>Gets or sets eBay's category of video games (searches for games are kept to it).</summary>
    public string EbayGameCategory { get; set; } = "139973";

    /// <summary>Gets or sets eBay's category of consoles (searches for consoles are kept to it).</summary>
    public string EbayConsoleCategory { get; set; } = "139971";

    /// <summary>
    /// Gets or sets a Gemini API key (https://aistudio.google.com/apikey), to recognise the games in a photo. Empty: no
    /// photos. Never commit a real value.
    /// </summary>
    public string AiApiKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the Gemini models to use, comma separated: when one is overloaded the next is asked.</summary>
    public string AiModels { get; set; } = "gemini-3.8-flash,gemini-3.6-flash,gemini-3.5-flash-lite";

    /// <summary>Gets or sets the Gemini API address.</summary>
    public string AiBaseUrl { get; set; } = "https://generativelanguage.googleapis.com/";

    /// <summary>Gets or sets after how many hours a product's price is checked again (the daily job and on opening it).</summary>
    public int PriceRefreshHours { get; set; } = 20;

    /// <summary>Gets or sets how many products the daily job checks at most in one run (each takes one eBay call per site).</summary>
    public int PriceBatch { get; set; } = 400;

    /// <summary>Gets or sets a value indicating whether the background jobs run (the daily price check and the day's value).</summary>
    public bool JobsEnabled { get; set; } = true;

    /// <summary>Gets or sets the time zone the days are counted in (the value chart, the price history).</summary>
    public string TimeZone { get; set; } = "Europe/Lisbon";

    /// <summary>Gets a value indicating whether the IGDB credentials are set.</summary>
    public bool HasIgdb => !string.IsNullOrWhiteSpace(IgdbClientId) && !string.IsNullOrWhiteSpace(IgdbClientSecret);

    /// <summary>Gets a value indicating whether the eBay keyset is set.</summary>
    public bool HasEbay => !string.IsNullOrWhiteSpace(EbayClientId) && !string.IsNullOrWhiteSpace(EbayClientSecret);

    /// <summary>Gets a value indicating whether the Gemini key is set.</summary>
    public bool HasAi => !string.IsNullOrWhiteSpace(AiApiKey);

    /// <summary>Gets the eBay sites, in order (EBAY_ES when none is set).</summary>
    public IReadOnlyList<string> Marketplaces
    {
        get
        {
            var sites = (EbayMarketplaces ?? string.Empty)
                .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(static site => site.ToUpperInvariant())
                .Distinct()
                .ToList();
            return sites.Count == 0 ? ["EBAY_ES"] : sites;
        }
    }
}
