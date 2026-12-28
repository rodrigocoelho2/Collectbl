using System.Text.RegularExpressions;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Library.Services;
using Collectbl.WebApi.Extensions.Globalization;
using Collectbl.WebApi.Features.Catalog.Models.DTOs;
using Collectbl.WebApi.Features.Prices.Services;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Catalog.Services;

/// <summary>
/// Looking things up to add them: games in the catalog, and what a barcode is.
/// </summary>
internal interface ICatalogService
{
    /// <summary>Searches the catalog.</summary>
    /// <param name="query">The text typed.</param>
    /// <param name="platformKey">Only games on this platform (null: any).</param>
    /// <returns>The games (none, with the problem, when IGDB can't be reached).</returns>
    Task<ServiceApiResponse<CatalogSearchDTO>> SearchAsync(string? query, string? platformKey);

    /// <summary>What a barcode is, from the eBay listings that have it.</summary>
    /// <param name="code">The digits under the barcode.</param>
    /// <returns>The title and the words to search.</returns>
    Task<ServiceApiResponse<BarcodeDTO>> BarcodeAsync(string? code);

    /// <summary>Recognises the games in a photo.</summary>
    /// <param name="item">The photo.</param>
    /// <returns>The games (none, with the problem, when Gemini can't read it now).</returns>
    Task<ServiceApiResponse<ShelfDTO>> ShelfAsync(ShelfRequest item);
}

/// <summary>
/// The catalog search and the barcode lookup.
/// </summary>
/// <param name="catalog">The catalog (IGDB, or none).</param>
/// <param name="ebay">eBay (barcodes).</param>
/// <param name="gemini">Reads photos.</param>
/// <param name="options">The eBay sites and the keys.</param>
/// <param name="globalizationHelper">Messages.</param>
/// <param name="logger">Logger.</param>
internal sealed partial class CatalogService(
    IGameCatalog catalog,
    EbayClient ebay,
    GeminiClient gemini,
    IOptions<CollectblOptions> options,
    IGlobalizationHelper globalizationHelper,
    ILogger<CatalogService> logger) : ICatalogService
{
    private const string FieldQuery = "Query";
    private const string FieldCode = "Code";
    private const string FieldImage = "Image";

    // 8 MB in base64.
    private const int MaxPhoto = 11 * 1024 * 1024;

    /// <summary>Words of a listing title that aren't the game's name.</summary>
    private static readonly string[] TitleNoise =
    [
        "pal", "ntsc", "esp", "eur", "ukv", "fah", "noe", "ita", "fra", "espanol", "spanish", "nuevo", "new", "sealed",
        "precintado", "completo", "complete", "cib", "boxed", "box", "caja", "manual", "ovp", "used", "usado", "juego",
        "game", "videojuego", "videogame", "original", "version", "edition", "edicion", "nintendo", "sony", "sega",
        "microsoft", "very", "good", "muy", "buen", "estado", "rare", "raro", "retro", "vintage",
    ];

    /// <inheritdoc />
    public async Task<ServiceApiResponse<CatalogSearchDTO>> SearchAsync(string? query, string? platformKey)
    {
        var text = (query ?? string.Empty).Trim();
        if (text.Length > 100)
        {
            var error = await globalizationHelper.ValidationErrorAsync(FieldQuery, nameof(TranslationKeys.TooLong), 100);
            return ServiceApiResponse<CatalogSearchDTO>.ValidationProblems(error.Message).AddError(FieldQuery, error.Message);
        }

        var result = new CatalogSearchDTO { Source = catalog.Source };
        if (text.Length < 2)
        {
            return ServiceApiResponse<CatalogSearchDTO>.Success(result);
        }

        try
        {
            var games = await catalog.SearchAsync(text, Platforms.IsKnown(platformKey) ? platformKey : null, 20);
            result.Games = [.. games.Where(static g => g.Platforms.Count > 0).Select(static g => new CatalogGameDTO
            {
                Id = g.Id,
                Name = g.Name,
                CoverImageId = g.CoverImageId,
                Year = g.Year,
                Platforms = g.Platforms,
            })];
        }
        catch (CatalogUnavailableException exception)
        {
            result.Problem = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.CatalogUnreachable), exception.Message);
        }

        return ServiceApiResponse<CatalogSearchDTO>.Success(result);
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<BarcodeDTO>> BarcodeAsync(string? code)
    {
        var digits = new string((code ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (digits.Length is < 8 or > 14)
        {
            var error = await globalizationHelper.ValidationErrorAsync(FieldCode, nameof(TranslationKeys.BarcodeInvalid));
            return ServiceApiResponse<BarcodeDTO>.ValidationProblems(error.Message).AddError(FieldCode, error.Message);
        }

        if (!options.Value.HasEbay)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PricesOff));
            return ServiceApiResponse<BarcodeDTO>.ValidationProblems(message).AddError(FieldCode, message);
        }

        var result = new BarcodeDTO { Code = digits };
        foreach (var site in options.Value.Marketplaces)
        {
            try
            {
                var listings = await ebay.GtinAsync(site, digits);
                if (listings.Count == 0)
                {
                    continue;
                }

                result.Found = true;
                result.Title = listings[0].Title;
                var named = listings.SelectMany(static l => ListingText.PlatformsIn(ListingText.Normalize(l.Title)))
                    .GroupBy(static key => key)
                    .OrderByDescending(static g => g.Count())
                    .FirstOrDefault();
                result.PlatformKey = named?.Key;
                result.Query = QueryFromTitle(listings[0].Title);
                break;
            }
            catch (PricesUnavailableException exception)
            {
                logger.LogWarning("Barcode {Code} on {Site}: {Problem}", digits, site, exception.Message);
            }
        }

        return ServiceApiResponse<BarcodeDTO>.Success(result);
    }

    /// <inheritdoc />
    public async Task<ServiceApiResponse<ShelfDTO>> ShelfAsync(ShelfRequest item)
    {
        if (!options.Value.HasAi)
        {
            var message = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.AiOff));
            return ServiceApiResponse<ShelfDTO>.ValidationProblems(message).AddError(string.Empty, message);
        }

        if (item.MimeType is not ("image/jpeg" or "image/png" or "image/webp")
            || string.IsNullOrWhiteSpace(item.Image) || item.Image.Length > MaxPhoto || !System.Buffers.Text.Base64.IsValid(item.Image))
        {
            var error = await globalizationHelper.ValidationErrorAsync(FieldImage, nameof(TranslationKeys.PhotoInvalid));
            return ServiceApiResponse<ShelfDTO>.ValidationProblems(error.Message).AddError(FieldImage, error.Message);
        }

        try
        {
            return ServiceApiResponse<ShelfDTO>.Success(new ShelfDTO { Games = await gemini.ReadShelfAsync(item.Image, item.MimeType) });
        }
        catch (PhotoUnreadableException exception)
        {
            return ServiceApiResponse<ShelfDTO>.Success(new ShelfDTO
            {
                Problem = exception.Busy
                    ? await globalizationHelper.TranslateAsync(nameof(TranslationKeys.AiBusy))
                    : await globalizationHelper.TranslateAsync(nameof(TranslationKeys.AiUnreachable), exception.Message),
            });
        }
    }

    /// <summary>
    /// The game's name out of a listing title: no platform, region, condition or filler words, nothing in brackets.
    /// </summary>
    /// <param name="title">The title.</param>
    /// <returns>The words to search the catalog with.</returns>
    internal static string QueryFromTitle(string title)
    {
        var text = ListingText.Normalize(Brackets().Replace(title, " "));
        foreach (var word in Platforms.All.SelectMany(static p => p.Words).Concat(TitleNoise).OrderByDescending(static w => w.Length))
        {
            text = (" " + text + " ").Replace(" " + word + " ", " ", StringComparison.Ordinal).Trim();
        }

        return string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6));
    }

    [GeneratedRegex(@"[\(\[][^\)\]]*[\)\]]")]
    private static partial Regex Brackets();
}
