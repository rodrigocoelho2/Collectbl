using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Sdk;
using Collectbl.Sdk.Models;
using Collectbl.Website.Helpers;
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
        return await ScreenAsync("Index", page, async p =>
        {
            var home = Api.ItemsHomeAsync(UserId);
            var items = Api.ItemsListAsync(UserId);
            p.Home = await home;
            p.Pieces = [.. (await items).Items
                .Where(static i => i.Status == ItemStatus.Owned)
                .OrderByDescending(static i => i.Value ?? -1m)
                .ThenBy(static i => i.Name, StringComparer.OrdinalIgnoreCase)
                .Take(MaxPieces)];
        });
    }

    // The most pieces to swipe through: the most valuable ones.
    private const int MaxPieces = 60;
}

/// <summary>
/// The covers, from this address: the page scripts read a cover's colour to paint the page with it, which a browser
/// only allows for images of the same site.
/// </summary>
/// <param name="httpClientFactory">Makes the HTTP client.</param>
[Authorize]
public sealed partial class CoverController(IHttpClientFactory httpClientFactory) : Controller
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "covers";

    /// <summary>A small cover.</summary>
    /// <param name="id">IGDB's image id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The image.</returns>
    [HttpGet("/cover/{id}.jpg")]
    [ResponseCache(Duration = 31536000, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Small(string id, CancellationToken cancellationToken)
    {
        if (!ImageId().IsMatch(id))
        {
            return NotFound();
        }

        try
        {
            using var response = await httpClientFactory.CreateClient(HttpClientName).GetAsync(new Uri(Igdb.Url(id, Igdb.CoverSmall)), cancellationToken);
            return response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.Ordinal) == true
                ? File(await response.Content.ReadAsByteArrayAsync(cancellationToken), "image/jpeg")
                : NotFound();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    [System.Text.RegularExpressions.GeneratedRegex("^[a-z0-9_]{1,40}$")]
    private static partial System.Text.RegularExpressions.Regex ImageId();
}

/// <summary>
/// The sets: the series an account has started, and what's missing.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class SetsController(CollectblClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The sets.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/sets")]
    public async Task<IActionResult> Index() =>
        await ScreenAsync("Index", Shell(new SetsPageModel(), AppSection.Sets), async p => p.Data = await Api.SetsListAsync(UserId));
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

    /// <summary>Check the values: every item's value and what makes it worth a second look.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/collection/check")]
    public async Task<IActionResult> Check()
    {
        var page = Shell(new ValueCheckPageModel(), AppSection.Check);
        return await ScreenAsync("Check", page, async p =>
        {
            p.PricesEnabled = (await Api.HealthGetAsync()).PricesEnabled;
            p.Questions = await Api.ItemsQuestionsAsync(UserId);
            p.Rows = ValueCheck.Rows((await Api.ItemsListAsync(UserId)).Items, DateTimeOffset.UtcNow);
            p.Text = ValueCheck.AsText(p.Rows);
        });
    }

    /// <summary>How many listings Check has to ask about (the number on its tab).</summary>
    /// <returns>The number, or the errors.</returns>
    [HttpGet("/collection/check/count")]
    public async Task<IActionResult> CheckCount() =>
        Json(await CallAsync(async () =>
        {
            var questions = await Api.ItemsQuestionsAsync(UserId);
            return questions.Questions.Count + questions.More;
        }));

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
                View = view is "list" or "grid" or "shelf" ? view : wishlist ? "grid" : "shelf",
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

    /// <summary>The item's price panel on its own (after a part or a listing changed, and on Home's side).</summary>
    /// <param name="id">The item.</param>
    /// <param name="home">On Home: with the facts and a way to the item's page.</param>
    /// <returns>The panel.</returns>
    [HttpGet("/items/{id:long}/panel")]
    public async Task<IActionResult> Panel(long id, bool home = false)
    {
        try
        {
            ViewData["Home"] = home;
            return PartialView("~/Views/Items/_Price.cshtml", PriceView.Of(await Api.ItemsDetailAsync(UserId, id)));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    /// <summary>Says whether a listing is the same thing as the item.</summary>
    /// <param name="id">The item.</param>
    /// <param name="form">The listing and what it is.</param>
    /// <returns>The item with its new value, or the errors.</returns>
    [HttpPost("/items/{id:long}/listing")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Listing(long id, [FromBody] ListingForm form) =>
        Json(await CallAsync(async () => (await Api.ItemsListingAsync(new ItemListingRequest { UserId = UserId, ItemId = id, ListingId = form.Id, Verdict = form.Verdict })).Item));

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
    /// <param name="mode">search, photo or shop.</param>
    /// <returns>The view.</returns>
    [HttpGet("/add")]
    public async Task<IActionResult> Index(string? q, string? platform, bool wishlist = false, string? mode = null)
    {
        var page = Shell(
            new AddPageModel
            {
                Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                Platform = Platforms.IsKnown(platform) ? Platforms.Get(platform).Key : null,
                Wishlist = wishlist,
                Mode = mode is "photo" or "shop" ? mode : "search",
            },
            AppSection.Add);
        return await ScreenAsync("Index", page, async p =>
        {
            var health = await Api.HealthGetAsync();
            p.Source = health.Source;
            p.PricesEnabled = health.PricesEnabled;
            p.AiEnabled = health.AiEnabled;
        });
    }

    /// <summary>Reads the games in a photo, as lines for the import list.</summary>
    /// <param name="form">The photo.</param>
    /// <returns>The lines, or why it couldn't.</returns>
    [HttpPost("/add/photo")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Photo([FromBody] ShelfRequest form) =>
        Json(await CallAsync(async () =>
        {
            var found = await Api.CatalogShelfAsync(form);
            return new { found.Problem, found.Games.Count, Text = ImportList.FromPhoto(found.Games) };
        }));

    /// <summary>What to know before paying for something in a shop.</summary>
    /// <param name="query">What it is.</param>
    /// <returns>The panel with the slider, or the problem.</returns>
    [HttpGet("/add/deal")]
    public async Task<IActionResult> Deal([FromQuery] NewItemQuery query)
    {
        try
        {
            ViewData["Query"] = query;
            return PartialView("_Deal", await Api.DealsCheckAsync(new DealRequest
            {
                UserId = UserId,
                Kind = query.Kind ?? ItemKind.Game,
                IgdbId = query.Igdb,
                Name = query.Name ?? (Platforms.IsKnown(query.Platform) ? Platforms.Get(query.Platform).Name : null),
                PlatformKey = query.Platform,
                CoverImageId = query.Cover,
                Year = query.Year,
            }));
        }
        catch (CollectblApiException exception)
        {
            return Content(string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message)), "text/plain");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return Content(ApiUnavailableMessage, "text/plain");
        }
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
            PaidPrice = query.Wishlist ? null : query.Paid,
            TargetPrice = query.Wishlist ? query.Paid : null,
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

    /// <summary>Add → Import list: the box to paste a list into.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/add/import")]
    public async Task<IActionResult> Import()
    {
        var page = Shell(new ImportPageModel(), AppSection.Add);
        return await ScreenAsync("Import", page, async p => p.Source = (await Api.HealthGetAsync()).Source);
    }

    /// <summary>Reads the list and looks every game up in the catalog, to check before adding.</summary>
    /// <param name="text">The list.</param>
    /// <returns>The view, with what each line will add.</returns>
    [HttpPost("/add/import/check")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportCheck([FromForm] string? text)
    {
        var page = Shell(new ImportPageModel { Text = text ?? string.Empty }, AppSection.Add);
        return await ScreenAsync("Import", page, async p =>
        {
            p.Source = (await Api.HealthGetAsync()).Source;
            var lines = ImportList.Parse(p.Text);
            if (lines.Count == 0)
            {
                p.Problem = "The list is empty.";
                return;
            }

            p.Rows = [.. lines.Select(static l => new ImportRow { Line = l })];
            var mine = (await Api.ItemsListAsync(UserId)).Items.Where(static i => i.Status == ItemStatus.Owned).ToList();
            foreach (var row in p.Rows)
            {
                row.Have = ImportList.Has(mine, row.Line.Request, null);
            }

            if (p.Source != CatalogSource.Igdb)
            {
                return;
            }

            // The WebApi keeps IGDB under its 4 requests a second; two at a time keeps the queue short.
            using var gate = new SemaphoreSlim(2);
            await Task.WhenAll(p.Rows.Where(static r => r.Line.IsValid && r.Line.Request.Kind == ItemKind.Game).Select(async row =>
            {
                await gate.WaitAsync();
                try
                {
                    var request = row.Line.Request;
                    (row.Candidates, row.Problem) = await LookUpAsync(request.Name ?? string.Empty, request.PlatformKey ?? Platforms.OtherKey, needCover: false);
                    (row.Pick, row.Sure) = ImportList.Match(request.Name ?? string.Empty, row.Candidates);
                    row.Have = ImportList.Has(mine, request, row.Pick >= 0 ? row.Candidates[row.Pick] : null);
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
                {
                    row.Candidates = [];
                    row.Problem = ApiUnavailableMessage;
                }
                finally
                {
                    gate.Release();
                }
            }));
        });
    }

    /// <summary>Back from the check to the box, with the list as it was.</summary>
    /// <param name="text">The list.</param>
    /// <returns>The view.</returns>
    [HttpPost("/add/import/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportEdit([FromForm] string? text)
    {
        var page = Shell(new ImportPageModel { Text = text ?? string.Empty }, AppSection.Add);
        return await ScreenAsync("Import", page, async p => p.Source = (await Api.HealthGetAsync()).Source);
    }

    /// <summary>Adds the lines ticked, with the catalog's game picked for each.</summary>
    /// <param name="text">The list (read again).</param>
    /// <returns>The shelf, or the list again with the lines that failed.</returns>
    [HttpPost("/add/import")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportSave([FromForm] string? text)
    {
        var lines = ImportList.Parse(text);
        var added = 0;
        var wished = 0;
        var failed = new List<string>();
        var problems = new List<string>();
        foreach (var line in lines.Where(static l => l.IsValid))
        {
            var number = line.Number.ToString(CultureInfo.InvariantCulture);
            if (Request.Form["include" + number] != "on")
            {
                continue;
            }

            var request = line.Request;
            request.UserId = UserId;
            if (ReadPick(Request.Form["pick" + number]) is { } pick && request.Kind == ItemKind.Game)
            {
                request.IgdbId = pick.Id;
                request.Year = pick.Year;
                request.CoverImageId = pick.Cover;
                request.Name = pick.Name;
            }

            try
            {
                await Api.ItemsSaveAsync(request);
                if (request.Status == ItemStatus.Wishlist)
                {
                    wished++;
                }
                else
                {
                    added++;
                }
            }
            catch (CollectblApiException exception)
            {
                failed.Add(line.Text);
                problems.Add($"Line {number}: {string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message))}");
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                failed.Add(line.Text);
                problems.Add($"Line {number}: {ApiUnavailableMessage}");
            }
        }

        var done = (added, wished) switch
        {
            (0, 0) => "Nothing was added.",
            (_, 0) => $"Added {Fmt.Plural(added, "thing", "things")} to the shelf.",
            (0, _) => $"Added {Fmt.Plural(wished, "thing", "things")} to the wishlist.",
            _ => $"Added {Fmt.Plural(added, "thing", "things")} to the shelf and {wished} to the wishlist.",
        };

        if (failed.Count == 0)
        {
            TempData["notice"] = done;
            return LocalRedirect(added == 0 && wished > 0 ? "/wishlist?sort=added" : "/collection?sort=added");
        }

        // What failed comes back in the box, to fix and try again; what was added stays added.
        var page = Shell(new ImportPageModel { Text = string.Join('\n', failed) }, AppSection.Add);
        page.Notice = added + wished > 0 ? done : null;
        page.Problem = string.Join(" ", problems);
        return await ScreenAsync("Import", page, async p => p.Source = (await Api.HealthGetAsync()).Source);
    }

    /// <summary>Add → Find covers: every game without a cover, looked up in the catalog by its name and platform.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/add/covers")]
    public async Task<IActionResult> Covers()
    {
        var page = Shell(new CoversPageModel(), AppSection.Add);
        return await ScreenAsync("Covers", page, async p =>
        {
            p.Source = (await Api.HealthGetAsync()).Source;
            var items = (await Api.ItemsListAsync(UserId)).Items;
            p.Rows = [.. items
                .Where(static i => i.Kind == ItemKind.Game && string.IsNullOrEmpty(i.CoverImageId))
                .OrderBy(static i => Platforms.All.ToList().IndexOf(Platforms.Get(i.PlatformKey)))
                .ThenBy(static i => i.Name, StringComparer.OrdinalIgnoreCase)
                .Select(static i => new CoverRow { Item = i })];
            if (p.Source != CatalogSource.Igdb)
            {
                return;
            }

            using var gate = new SemaphoreSlim(2);
            await Task.WhenAll(p.Rows.Select(async row =>
            {
                await gate.WaitAsync();
                try
                {
                    (row.Candidates, row.Problem) = await LookUpAsync(row.Item.Name, row.Item.PlatformKey, needCover: true);
                    (row.Pick, row.Sure) = ImportList.Match(row.Item.Name, row.Candidates);
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
                {
                    row.Problem = ApiUnavailableMessage;
                }
                finally
                {
                    gate.Release();
                }
            }));
        });
    }

    /// <summary>Gives each game ticked the catalog's game picked for it: its name, year and cover.</summary>
    /// <returns>The shelf, or the page again with what failed.</returns>
    [HttpPost("/add/covers")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CoversSave()
    {
        List<ItemDTO> items;
        try
        {
            items = (await Api.ItemsListAsync(UserId)).Items;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or CollectblApiException)
        {
            TempData["problem"] = ApiUnavailableMessage;
            return LocalRedirect("/add/covers");
        }

        var fixedCount = 0;
        var problems = new List<string>();
        foreach (var item in items.Where(static i => i.Kind == ItemKind.Game))
        {
            var id = item.Id.ToString(CultureInfo.InvariantCulture);
            if (Request.Form["include" + id] != "on" || ReadPick(Request.Form["pick" + id]) is not { } pick)
            {
                continue;
            }

            var request = ItemForm.From(item).ToRequest(UserId, item.Id);
            request.IgdbId = pick.Id;
            request.Year = pick.Year;
            request.CoverImageId = pick.Cover;
            request.Name = pick.Name;
            try
            {
                await Api.ItemsSaveAsync(request);
                fixedCount++;
            }
            catch (CollectblApiException exception)
            {
                problems.Add($"{item.Name}: {string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message))}");
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                problems.Add($"{item.Name}: {ApiUnavailableMessage}");
            }
        }

        if (fixedCount > 0)
        {
            TempData["notice"] = $"{Fmt.Plural(fixedCount, "game has", "games have")} {(fixedCount == 1 ? "its" : "their")} cover now.";
        }

        if (problems.Count > 0)
        {
            TempData["problem"] = string.Join(" ", problems);
            return LocalRedirect("/add/covers");
        }

        return LocalRedirect(fixedCount > 0 ? "/collection?sort=added" : "/add/covers");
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

    /// <summary>
    /// Looks a game up by its name on its platform, and when that finds nothing, by simpler words
    /// (<see cref="ImportList.SimplerQueries"/>).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="platform">The platform's key.</param>
    /// <param name="needCover">Whether only games with a cover count.</param>
    /// <returns>Up to 8 games, and why there are none when the catalog didn't answer.</returns>
    private async Task<(List<CatalogGameDTO> Games, string? Problem)> LookUpAsync(string name, string platform, bool needCover)
    {
        string? problem = null;
        foreach (var query in new[] { name }.Concat(ImportList.SimplerQueries(name)))
        {
            var found = await Api.CatalogSearchAsync(query, platform);
            problem ??= found.Problem;
            var games = found.Games.Where(g => !needCover || !string.IsNullOrEmpty(g.CoverImageId)).Take(8).ToList();
            if (games.Count > 0)
            {
                return (games, null);
            }
        }

        return ([], problem);
    }

    /// <summary>
    /// The catalog game an import line's picker sent: "id~year~cover~name" (empty: added by hand).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The game, or null.</returns>
    internal static (int Id, int? Year, string? Cover, string Name)? ReadPick(string? value)
    {
        var parts = (value ?? string.Empty).Split('~', 4);
        if (parts.Length != 4 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || parts[3].Length == 0)
        {
            return null;
        }

        int? year = int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var y) ? y : null;
        return (id, year, parts[2].Length > 0 ? parts[2] : null, parts[3]);
    }

    /// <summary>
    /// The value of an import line's picker for a catalog game.
    /// </summary>
    /// <param name="game">The game.</param>
    /// <returns>"id~year~cover~name".</returns>
    public static string PickValue(CatalogGameDTO game) =>
        string.Create(CultureInfo.InvariantCulture, $"{game.Id}~{game.Year}~{game.CoverImageId}~{game.Name}");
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

    /// <summary>Checks every price on eBay now, in the background, instead of waiting for the morning.</summary>
    /// <returns>Back to the settings, with how long it takes.</returns>
    [HttpPost("/settings/check-prices")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckPrices()
    {
        try
        {
            var started = await Api.ItemsCheckAsync(UserId);
            TempData["notice"] = started switch
            {
                { AlreadyRunning: true } => "A check of every price is already running: give it a few minutes.",
                { Products: 0 } => "There's nothing on your shelf or wishlist to check yet.",
                { Products: var n } => $"Checking {Fmt.Plural(n, "thing", "things")} on eBay in the background: about {Math.Max(1, (int)Math.Ceiling(n * 1.2 / 60))} min. The values fill in as it goes.",
            };
        }
        catch (CollectblApiException exception)
        {
            TempData["problem"] = string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            TempData["problem"] = ApiUnavailableMessage;
        }

        return LocalRedirect("/settings#prices");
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

/// <summary>What someone says about a listing.</summary>
public sealed class ListingForm
{
    /// <summary>Gets or sets eBay's item id.</summary>
    public string? Id { get; set; }

    /// <summary>Gets or sets what it is.</summary>
    public ListingVerdict Verdict { get; set; }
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

    /// <summary>Gets or sets what it costs (from "I'm in a shop").</summary>
    public string? Paid { get; set; }
}
