using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Sdk;
using Collectbl.Sdk.Models;
using Collectbl.Website.Model;
using Collectbl.Website.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Collectbl.Website.Controllers;

/// <summary>
/// Home: what the collection is worth, how it moved, and what stands out.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class HomeController(CollectblClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The home page.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        var page = Shell(new HomePageModel(), AppSection.Home);
        return await ScreenAsync("Index", page, async p => p.Home = await Api.ItemsHomeAsync(UserId));
    }
}

/// <summary>
/// The shelf (everything owned) and the wishlist: filters by kind and platform, a search, the order and two views.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class CollectionController(CollectblClient apiClient) : WebsiteBaseController(apiClient)
{
    private static readonly string[] Sorts = ["value", "name", "added", "platform", "gain", "year"];

    /// <summary>The shelf.</summary>
    /// <param name="kind">games, consoles, accessories (empty: everything).</param>
    /// <param name="platform">A platform's key.</param>
    /// <param name="sort">The order.</param>
    /// <param name="view">grid or list.</param>
    /// <param name="q">Text to filter by.</param>
    /// <returns>The view.</returns>
    [HttpGet("/collection")]
    public Task<IActionResult> Index(string? kind, string? platform, string? sort, string? view, string? q) =>
        PageAsync(false, kind, platform, sort, view, q);

    /// <summary>The wishlist.</summary>
    /// <param name="kind">games, consoles, accessories (empty: everything).</param>
    /// <param name="platform">A platform's key.</param>
    /// <param name="sort">The order.</param>
    /// <param name="view">grid or list.</param>
    /// <param name="q">Text to filter by.</param>
    /// <returns>The view.</returns>
    [HttpGet("/wishlist")]
    public Task<IActionResult> Wishlist(string? kind, string? platform, string? sort, string? view, string? q) =>
        PageAsync(true, kind, platform, sort, view, q);

    private async Task<IActionResult> PageAsync(bool wishlist, string? kind, string? platform, string? sort, string? view, string? q)
    {
        var page = Shell(
            new CollectionPageModel
            {
                IsWishlist = wishlist,
                Kind = kind switch
                {
                    "game" or "games" => ItemKind.Game,
                    "console" or "consoles" => ItemKind.Console,
                    "accessory" or "accessories" => ItemKind.Accessory,
                    _ => null,
                },
                Platform = Platforms.IsKnown(platform) ? Platforms.Get(platform).Key : null,
                Sort = sort is not null && Sorts.Contains(sort) ? sort : "value",
                View = view == "list" ? "list" : "grid",
                Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            },
            wishlist ? AppSection.Wishlist : AppSection.Collection);
        return await ScreenAsync("~/Views/Collection/Index.cshtml", page, async p => p.Collection = await Api.ItemsListAsync(UserId));
    }
}

/// <summary>
/// An item's page and what can be done there: the parts, the price check, the edit form, moving it from the wishlist
/// to the shelf, taking it away.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class ItemsController(CollectblClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The item's page.</summary>
    /// <param name="id">The item.</param>
    /// <param name="edit">Open the edit form at once.</param>
    /// <param name="added">It was just added.</param>
    /// <returns>The view.</returns>
    [HttpGet("/items/{id:long}")]
    public async Task<IActionResult> Index(long id, bool edit = false, bool added = false)
    {
        var page = Shell(new ItemPageModel { Editing = edit, JustAdded = added }, AppSection.Collection);
        try
        {
            page.Detail = await Api.ItemsDetailAsync(UserId, id);
        }
        catch (CollectblApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            TempData["problem"] = "That isn't in your collection any more.";
            return LocalRedirect("/collection");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
        {
            page.Unavailable = exception is CollectblApiException api ? api.Message : ApiUnavailableMessage;
            return View("~/Views/Shared/Unavailable.cshtml", page);
        }

        if (page.Detail.Item.Status == ItemStatus.Wishlist)
        {
            page.Section = AppSection.Wishlist;
        }

        return View("Index", page);
    }

    /// <summary>Sets what a copy has (the toggles on the page).</summary>
    /// <param name="id">The item.</param>
    /// <param name="form">The parts.</param>
    /// <returns>The item with its new value, or the errors.</returns>
    [HttpPost("/items/{id:long}/parts")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Parts(long id, [FromBody] PartsForm form) =>
        Json(await CallAsync(() => Api.ItemsPartsAsync(new ItemPartsRequest
        {
            UserId = UserId,
            ItemId = id,
            HasItem = form.HasItem,
            HasBox = form.HasBox,
            HasManual = form.HasManual,
            HasExtras = form.HasExtras,
            IsSealed = form.IsSealed,
        })));

    /// <summary>Checks the price on eBay now, or with other search words.</summary>
    /// <param name="id">The item.</param>
    /// <param name="form">Whether the words change, and to what.</param>
    /// <returns>The item's page data, or the errors.</returns>
    [HttpPost("/items/{id:long}/price")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Price(long id, [FromBody] PriceForm form) =>
        Json(await CallAsync(() => Api.ItemsPriceAsync(new ItemPriceRequest { UserId = UserId, ItemId = id, SetQuery = form.SetQuery, Query = form.Query })));

    /// <summary>Saves the edit form.</summary>
    /// <param name="id">The item.</param>
    /// <param name="form">The form.</param>
    /// <returns>Back to the item.</returns>
    [HttpPost("/items/{id:long}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Save(long id, [FromForm] ItemForm form) =>
        FormAsync(() => Api.ItemsSaveAsync(form.ToRequest(UserId, id)), "Saved.", $"/items/{id.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>Moves a wishlisted thing to the shelf ("Got it").</summary>
    /// <param name="id">The item.</param>
    /// <param name="paidPrice">What was paid, if said.</param>
    /// <returns>Back to the item.</returns>
    [HttpPost("/items/{id:long}/got-it")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GotIt(long id, [FromForm] string? paidPrice)
    {
        var back = $"/items/{id.ToString(CultureInfo.InvariantCulture)}";
        return await FormAsync(
            async () =>
            {
                var item = (await Api.ItemsDetailAsync(UserId, id)).Item;
                var form = ItemForm.From(item);
                form.Status = ItemStatus.Owned;
                form.PaidPrice = string.IsNullOrWhiteSpace(paidPrice) ? form.PaidPrice : paidPrice;
                form.PaidOn ??= Helpers.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                await Api.ItemsSaveAsync(form.ToRequest(UserId, id));
            },
            "On the shelf. Nice find!",
            back);
    }

    /// <summary>Takes an item away.</summary>
    /// <param name="id">The item.</param>
    /// <returns>Back to the shelf (or the wishlist).</returns>
    [HttpPost("/items/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(long id) =>
        FormAsync(() => Api.ItemsDeleteAsync(UserId, id), "Taken off your shelf.", "/collection");
}

/// <summary>
/// Adding something: search the catalog (or read a barcode), pick the platform, fill in the copy.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class AddController(CollectblClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The search.</summary>
    /// <param name="q">Text to search with at once.</param>
    /// <param name="platform">Platform to search on.</param>
    /// <param name="wishlist">Add to the wishlist.</param>
    /// <returns>The view.</returns>
    [HttpGet("/add")]
    public async Task<IActionResult> Index(string? q, string? platform, bool wishlist = false)
    {
        var page = Shell(
            new AddPageModel
            {
                Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                Platform = Platforms.IsKnown(platform) ? Platforms.Get(platform).Key : null,
                Wishlist = wishlist,
            },
            AppSection.Add);
        return await ScreenAsync("Index", page, async p =>
        {
            var health = await Api.HealthGetAsync();
            p.Source = health.Source;
            p.PricesEnabled = health.PricesEnabled;
        });
    }

    /// <summary>The form for one thing (prefilled from the search, or empty for one typed in by hand).</summary>
    /// <param name="query">What was picked.</param>
    /// <returns>The view.</returns>
    [HttpGet("/add/new")]
    public IActionResult New([FromQuery] NewItemQuery query)
    {
        var form = new ItemForm
        {
            Kind = query.Kind ?? ItemKind.Game,
            IgdbId = query.Igdb,
            Name = query.Name,
            PlatformKey = Platforms.IsKnown(query.Platform) ? Platforms.Get(query.Platform).Key : null,
            CoverImageId = query.Cover,
            Year = query.Year,
            Status = query.Wishlist ? ItemStatus.Wishlist : ItemStatus.Owned,
        };

        // A console's name is its platform's; a game in a disc case usually has its manual.
        if (form.Kind == ItemKind.Console && form.PlatformKey is { } key && string.IsNullOrWhiteSpace(form.Name))
        {
            form.Name = Platforms.Get(key).Name;
        }

        var page = Shell(new NewItemPageModel { Form = form }, AppSection.Add);
        return View("New", page);
    }

    /// <summary>Adds what the form says and opens its page.</summary>
    /// <param name="form">The form.</param>
    /// <returns>The new item's page, or the form again with the problem.</returns>
    [HttpPost("/add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] ItemForm form)
    {
        try
        {
            var item = await Api.ItemsSaveAsync(form.ToRequest(UserId, null));
            return LocalRedirect($"/items/{item.Id.ToString(CultureInfo.InvariantCulture)}?added=true");
        }
        catch (CollectblApiException exception)
        {
            var page = Shell(new NewItemPageModel { Form = form }, AppSection.Add);
            page.Problem = string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message));
            return View("New", page);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            var page = Shell(new NewItemPageModel { Form = form }, AppSection.Add);
            page.Problem = ApiUnavailableMessage;
            return View("New", page);
        }
    }

    /// <summary>The live search of the add page.</summary>
    /// <param name="q">The text typed.</param>
    /// <param name="platform">Only games on this platform.</param>
    /// <returns>The games, or the errors.</returns>
    [HttpGet("/add/search")]
    public async Task<IActionResult> Search(string? q, string? platform) =>
        Json(await CallAsync(() => Api.CatalogSearchAsync(q, platform)));

    /// <summary>What a barcode is.</summary>
    /// <param name="code">The digits.</param>
    /// <returns>The title and the words to search, or the errors.</returns>
    [HttpGet("/add/barcode")]
    public async Task<IActionResult> Barcode(string? code) =>
        Json(await CallAsync(() => Api.CatalogBarcodeAsync(code ?? string.Empty)));
}

/// <summary>
/// Settings: the account, the colour, Discord, the password, what's switched on, and (admins) the other accounts.
/// </summary>
/// <param name="apiClient">The API client.</param>
/// <param name="options">Sign-in settings.</param>
public sealed class SettingsController(CollectblClient apiClient, IOptions<WebsiteOptions> options) : WebsiteBaseController(apiClient)
{
    /// <summary>The settings page.</summary>
    /// <param name="discord">What just happened with Discord (linked, unlinked, taken, failed), for a note.</param>
    /// <returns>The view.</returns>
    [HttpGet("/settings")]
    public async Task<IActionResult> Index(string? discord = null)
    {
        var page = Shell(new SettingsPageModel { UserId = UserId, DiscordEnabled = options.Value.DiscordEnabled, DiscordNote = discord }, AppSection.Settings);
        return await ScreenAsync("Index", page, async p =>
        {
            var me = await Api.UserGetAsync(UserId);
            p.HasPassword = me.HasPassword;
            p.DiscordLinked = me.DiscordLinked;
            p.DiscordName = me.DiscordName;
            p.Health = await Api.HealthGetAsync();
            if (p.IsAdmin)
            {
                p.Users = await Api.UserListAsync();
            }
        });
    }

    /// <summary>Sends the browser to Discord to link a Discord account to this account.</summary>
    /// <returns>A redirect to Discord.</returns>
    [HttpPost("/settings/discord")]
    [ValidateAntiForgeryToken]
    public IActionResult DiscordLink()
    {
        if (!options.Value.DiscordEnabled)
        {
            return NotFound();
        }

        var properties = new AuthenticationProperties { RedirectUri = "/sign-in/discord/done" };
        properties.Items[DiscordAuthentication.ModeKey] = "link";
        return Challenge(properties, DiscordAuthentication.Scheme);
    }

    /// <summary>Unlinks the Discord account (the password still signs in).</summary>
    /// <returns>Back to Settings with a note.</returns>
    [HttpPost("/settings/discord/unlink")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DiscordUnlink()
    {
        try
        {
            await Api.UserDiscordLinkAsync(new UserDiscordLinkRequest { Id = UserId });
        }
        catch (CollectblApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return Redirect("/settings?discord=needs-password#discord");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
        {
            return Redirect("/settings?discord=failed#discord");
        }

        return Redirect("/settings?discord=unlinked#discord");
    }

    /// <summary>Changes the colour theme (the page repaints with it).</summary>
    /// <param name="form">The theme.</param>
    /// <returns>The account, or the errors.</returns>
    [HttpPost("/settings/accent")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accent([FromBody] AccentForm form)
    {
        var result = await CallAsync(() => Api.UserAccentAsync(new UserAccentRequest { Id = UserId, Accent = form.Accent }));
        if (result.IsValid && result.Data is { } user)
        {
            await CollectblAuthentication.RefreshAsync(HttpContext, user);
        }

        return Json(result);
    }

    /// <summary>Changes the password (the other devices are signed out).</summary>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">The new one.</param>
    /// <param name="confirmPassword">The new one again.</param>
    /// <returns>Back to the settings, signed in again.</returns>
    [HttpPost("/settings/password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password([FromForm] string? currentPassword, [FromForm] string? newPassword, [FromForm] string? confirmPassword)
    {
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            TempData["problem"] = "The two new passwords are different.";
            return LocalRedirect("/settings");
        }

        return await FormAsync(
            async () =>
            {
                var user = await Api.UserPasswordAsync(new UserPasswordRequest { Id = UserId, CurrentPassword = currentPassword, NewPassword = newPassword });
                await CollectblAuthentication.SignInAsync(HttpContext, user, remember: true, rememberDays: options.Value.RememberDays);
            },
            "Password changed. Your other devices are signed out.",
            "/settings");
    }

    /// <summary>Deletes another account (admins only).</summary>
    /// <param name="id">The account.</param>
    /// <returns>Back to the settings.</returns>
    [HttpPost("/settings/delete-user")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> DeleteUser([FromForm] string? id) =>
        id == UserId
            ? Task.FromResult<IActionResult>(LocalRedirect("/settings"))
            : FormAsync(() => Api.UserDeleteAsync(id ?? string.Empty), "Account deleted.", "/settings");
}

/// <summary>The colour theme from the settings' swatches.</summary>
public sealed class AccentForm
{
    /// <summary>Gets or sets the theme's key.</summary>
    public string? Accent { get; set; }
}

/// <summary>The parts toggles of the item page.</summary>
public sealed class PartsForm
{
    /// <summary>Gets or sets a value indicating whether the cartridge, disc or console is there.</summary>
    public bool HasItem { get; set; }

    /// <summary>Gets or sets a value indicating whether the box is there.</summary>
    public bool HasBox { get; set; }

    /// <summary>Gets or sets a value indicating whether the manual is there.</summary>
    public bool HasManual { get; set; }

    /// <summary>Gets or sets a value indicating whether the inserts are there.</summary>
    public bool HasExtras { get; set; }

    /// <summary>Gets or sets a value indicating whether it's sealed.</summary>
    public bool IsSealed { get; set; }
}

/// <summary>The price check of the item page.</summary>
public sealed class PriceForm
{
    /// <summary>Gets or sets a value indicating whether the search words change.</summary>
    public bool SetQuery { get; set; }

    /// <summary>Gets or sets the new search words (empty: back to the name's).</summary>
    public string? Query { get; set; }
}

/// <summary>What the add page's search picked (the address of the form).</summary>
public sealed class NewItemQuery
{
    /// <summary>Gets or sets what it is.</summary>
    public ItemKind? Kind { get; set; }

    /// <summary>Gets or sets IGDB's id.</summary>
    public int? Igdb { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the platform.</summary>
    public string? Platform { get; set; }

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? Cover { get; set; }

    /// <summary>Gets or sets the year.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets a value indicating whether it goes to the wishlist.</summary>
    public bool Wishlist { get; set; }
}
