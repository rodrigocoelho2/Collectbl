using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Collectbl.Library.Enums;
using Collectbl.Library.Validation;
using Collectbl.Sdk.Models;

namespace Collectbl.Sdk;

/// <summary>
/// Typed client of Collectbl.WebApi. Method names follow the API operation ids ({Feature}{Operation}Async).
/// Register with <see cref="ServiceCollectionExtensions.AddCollectblClient"/>, which sets the base address and the x-api-key header.
/// </summary>
/// <param name="httpClient">The configured HttpClient.</param>
public sealed class CollectblClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    // ----- User -----

    /// <summary>How many accounts exist.</summary>
    /// <returns>The status.</returns>
    public Task<UserStatusDTO> UserStatusAsync() => GetAsync<UserStatusDTO>("user/status");

    /// <summary>Lists every account.</summary>
    /// <returns>The accounts.</returns>
    public Task<List<UserDTO>> UserListAsync() => GetAsync<List<UserDTO>>("user/list");

    /// <summary>Gets one account.</summary>
    /// <param name="identifier">The account id.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserGetAsync(string identifier) => GetAsync<UserDTO>($"user?identifier={Uri.EscapeDataString(identifier)}");

    /// <summary>Creates an account (the first one is an admin).</summary>
    /// <param name="item">User name and password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserCreateAsync(UserCreateRequest item) => PostAsync<UserDTO>("user", item);

    /// <summary>Checks a user name and password.</summary>
    /// <param name="item">User name and password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserSignInAsync(UserSignInRequest item) => PostAsync<UserDTO>("user/signin", item);

    /// <summary>Finds the account a Discord account is linked to (a <see cref="CollectblApiException"/> with 404 when none).</summary>
    /// <param name="item">The Discord account's id.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordSignInAsync(UserDiscordSignInRequest item) => PostAsync<UserDTO>("user/discord/signin", item);

    /// <summary>Creates an account that signs in with Discord (no password until one is set).</summary>
    /// <param name="item">The user name and the Discord account.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordCreateAsync(UserDiscordCreateRequest item) => PostAsync<UserDTO>("user/discord/create", item);

    /// <summary>Links a Discord account to an account, or unlinks it (no DiscordId).</summary>
    /// <param name="item">The account and the Discord account.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordLinkAsync(UserDiscordLinkRequest item) => PostAsync<UserDTO>("user/discord", item);

    /// <summary>Changes a password.</summary>
    /// <param name="item">The account, current and new password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserPasswordAsync(UserPasswordRequest item) => PostAsync<UserDTO>("user/password", item);

    /// <summary>Deletes an account and its data.</summary>
    /// <param name="identifier">The account id.</param>
    /// <returns>A task that completes on success.</returns>
    public Task UserDeleteAsync(string identifier) => DeleteAsync($"user?identifier={Uri.EscapeDataString(identifier)}");

    /// <summary>Saves the colour theme an account picked.</summary>
    /// <param name="item">The account and the theme.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserAccentAsync(UserAccentRequest item) => PostAsync<UserDTO>("user/accent", item);

    // ----- Items -----

    /// <summary>Every item of an account.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The items.</returns>
    public Task<CollectionDTO> ItemsListAsync(string userId) => GetAsync<CollectionDTO>($"items?userId={Uri.EscapeDataString(userId)}");

    /// <summary>The home page.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The value and what stands out.</returns>
    public Task<HomeDTO> ItemsHomeAsync(string userId) => GetAsync<HomeDTO>($"items/home?userId={Uri.EscapeDataString(userId)}");

    /// <summary>One item's page.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The item, its price history and listings.</returns>
    public Task<ItemDetailDTO> ItemsDetailAsync(string userId, long itemId) =>
        GetAsync<ItemDetailDTO>($"items/detail?userId={Uri.EscapeDataString(userId)}&itemId={itemId.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>Adds an item or changes one.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item.</returns>
    public Task<ItemDTO> ItemsSaveAsync(ItemSaveRequest item) => PostAsync<ItemDTO>("items", item);

    /// <summary>Sets what a copy has.</summary>
    /// <param name="item">The parts.</param>
    /// <returns>The item.</returns>
    public Task<ItemDTO> ItemsPartsAsync(ItemPartsRequest item) => PostAsync<ItemDTO>("items/parts", item);

    /// <summary>Checks an item's price on eBay now, or with other search words.</summary>
    /// <param name="item">The item and the words.</param>
    /// <returns>The item's page.</returns>
    public Task<ItemDetailDTO> ItemsPriceAsync(ItemPriceRequest item) => PostAsync<ItemDetailDTO>("items/price", item);

    /// <summary>Checks every price of an account on eBay now, in the background.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>How many products are being checked.</returns>
    public Task<ItemCheckDTO> ItemsCheckAsync(string userId) => PostAsync<ItemCheckDTO>("items/check", new ItemCheckRequest { UserId = userId });

    /// <summary>Takes an item away.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>A task that completes on success.</returns>
    public Task ItemsDeleteAsync(string userId, long itemId) =>
        DeleteAsync($"items?userId={Uri.EscapeDataString(userId)}&itemId={itemId.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>Says whether a listing is the same thing as an item; the price is worked out again at once.</summary>
    /// <param name="item">The listing and what it is.</param>
    /// <returns>The item's page.</returns>
    public Task<ItemDetailDTO> ItemsListingAsync(ItemListingRequest item) => PostAsync<ItemDetailDTO>("items/listing", item);

    /// <summary>The listings the guide isn't sure of (Check).</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The questions, the ones that change a value the most first.</returns>
    public Task<QuestionsDTO> ItemsQuestionsAsync(string userId) => GetAsync<QuestionsDTO>($"items/questions?userId={Uri.EscapeDataString(userId)}");

    // ----- Sets and deals -----

    /// <summary>The sets an account has at least one game of.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The sets.</returns>
    public Task<SetsDTO> SetsListAsync(string userId) => GetAsync<SetsDTO>($"sets?userId={Uri.EscapeDataString(userId)}");

    /// <summary>What to know before paying for something in a shop.</summary>
    /// <param name="item">The thing.</param>
    /// <returns>What it goes for.</returns>
    public Task<DealDTO> DealsCheckAsync(DealRequest item) => PostAsync<DealDTO>("deals", item);

    // ----- Catalog -----

    /// <summary>Recognises the games in a photo.</summary>
    /// <param name="item">The photo.</param>
    /// <returns>The games.</returns>
    public Task<ShelfDTO> CatalogShelfAsync(ShelfRequest item) => PostAsync<ShelfDTO>("catalog/shelf", item);

    /// <summary>Searches the game catalog.</summary>
    /// <param name="query">The text typed.</param>
    /// <param name="platform">Only games on this platform (null: any).</param>
    /// <returns>The games.</returns>
    public Task<CatalogSearchDTO> CatalogSearchAsync(string? query, string? platform = null) =>
        GetAsync<CatalogSearchDTO>($"catalog/search?query={Uri.EscapeDataString(query ?? string.Empty)}&platform={Uri.EscapeDataString(platform ?? string.Empty)}");

    /// <summary>What a barcode is.</summary>
    /// <param name="code">The digits under the barcode.</param>
    /// <returns>The title and the words to search.</returns>
    public Task<BarcodeDTO> CatalogBarcodeAsync(string code) => GetAsync<BarcodeDTO>($"catalog/barcode?code={Uri.EscapeDataString(code)}");

    // ----- Health -----

    /// <summary>Whether the WebApi and its database answer, the catalog in use and whether the price guide is on.</summary>
    /// <returns>The health.</returns>
    public Task<HealthDTO> HealthGetAsync() => GetAsync<HealthDTO>("health");

    private async Task<T> GetAsync<T>(string path)
    {
        using var response = await httpClient.GetAsync(path);
        return await ReadAsync<T>(response);
    }

    private async Task<T> PostAsync<T>(string path, object? body)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, SerializerOptions);
        return await ReadAsync<T>(response);
    }

    private async Task DeleteAsync(string path)
    {
        using var response = await httpClient.DeleteAsync(path);
        await EnsureSuccessAsync(response);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(SerializerOptions))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiValidationProblemDetails? problems = null;
        try
        {
            problems = await response.Content.ReadFromJsonAsync<ApiValidationProblemDetails>(SerializerOptions);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Not a problem body (an empty 401, an HTML error page).
        }

        throw new CollectblApiException(response.StatusCode, problems);
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
