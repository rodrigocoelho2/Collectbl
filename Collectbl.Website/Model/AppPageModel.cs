using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Sdk.Models;

namespace Collectbl.Website.Model;

/// <summary>The screens of the app (picks the highlighted tab).</summary>
public enum AppSection
{
    /// <summary>Home: the value, the chart and what stands out.</summary>
    Home,

    /// <summary>The shelf: everything owned.</summary>
    Collection,

    /// <summary>The wishlist.</summary>
    Wishlist,

    /// <summary>The sets worth finishing.</summary>
    Sets,

    /// <summary>Check: the listings and values worth a look.</summary>
    Check,

    /// <summary>Adding something.</summary>
    Add,

    /// <summary>Settings.</summary>
    Settings,
}

/// <summary>
/// What every signed-in screen needs for the shell: who's signed in and which tab is on.
/// </summary>
public class AppPageModel
{
    /// <summary>The product name.</summary>
    public const string ProductName = "Collectbl";

    /// <summary>The version shown in the app.</summary>
    public const string CurrentVersion = "v2.0";

    /// <summary>Gets or sets the signed-in user name.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Gets or sets the signed-in account's id.</summary>
    public string MyId { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the signed-in account is an admin.</summary>
    public bool IsAdmin { get; set; }

    /// <summary>Gets or sets the screen.</summary>
    public AppSection Section { get; set; }

    /// <summary>Gets or sets a message when the WebApi can't be reached (the screen shows it instead of data).</summary>
    public string? Unavailable { get; set; }

    /// <summary>Gets or sets a one-off message at the top of the page (after a form was sent).</summary>
    public string? Notice { get; set; }

    /// <summary>Gets or sets a one-off problem at the top of the page (after a form was sent).</summary>
    public string? Problem { get; set; }

}

/// <summary>The home page.</summary>
public sealed class HomePageModel : AppPageModel
{
    /// <summary>Gets or sets the data.</summary>
    public HomeDTO Home { get; set; } = new();

    /// <summary>Gets or sets what's on the shelf, the most valuable first: the pieces to swipe through and the spines.</summary>
    public List<ItemDTO> Pieces { get; set; } = [];
}

/// <summary>The shelf or the wishlist.</summary>
public sealed class CollectionPageModel : AppPageModel
{
    /// <summary>Gets or sets every item of the account (the page keeps the ones of its tab).</summary>
    public CollectionDTO Collection { get; set; } = new();

    /// <summary>Gets or sets a value indicating whether this is the wishlist.</summary>
    public bool IsWishlist { get; set; }

    /// <summary>Gets or sets the kind shown (null: everything).</summary>
    public ItemKind? Kind { get; set; }

    /// <summary>Gets or sets the platform shown (null: every platform).</summary>
    public string? Platform { get; set; }

    /// <summary>Gets or sets the order (value, name, added, platform, gain).</summary>
    public string Sort { get; set; } = "value";

    /// <summary>Gets or sets the text filtered by.</summary>
    public string? Query { get; set; }

    /// <summary>Gets or sets the view (shelf: the spines; grid: the covers; list).</summary>
    public string View { get; set; } = "shelf";

    /// <summary>Gets the platforms shown, in the list's order, with their items (a shelf each).</summary>
    public List<(Platform Platform, List<ItemDTO> Items)> Boards =>
        [.. Shown.GroupBy(static i => i.PlatformKey).Select(static g => (Platforms.Get(g.Key), g.ToList())).OrderBy(static b => IndexOf(b.Item1.Key))];

    /// <summary>Gets the items of the tab (owned or wishlisted), before the filters.</summary>
    public List<ItemDTO> InTab => [.. Collection.Items.Where(i => i.Status == (IsWishlist ? ItemStatus.Wishlist : ItemStatus.Owned))];

    /// <summary>Gets the items shown: the tab's, filtered and sorted.</summary>
    public List<ItemDTO> Shown
    {
        get
        {
            IEnumerable<ItemDTO> items = InTab;
            if (Kind is { } kind)
            {
                items = kind == ItemKind.Accessory
                    ? items.Where(static i => i.Kind is ItemKind.Accessory or ItemKind.Other)
                    : items.Where(i => i.Kind == kind);
            }

            if (!string.IsNullOrEmpty(Platform))
            {
                items = items.Where(i => i.PlatformKey == Platform);
            }

            if (!string.IsNullOrWhiteSpace(Query))
            {
                var words = Query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                items = items.Where(i => words.All(w =>
                    i.Name.Contains(w, StringComparison.OrdinalIgnoreCase)
                    || Platforms.Get(i.PlatformKey).Name.Contains(w, StringComparison.OrdinalIgnoreCase)
                    || (i.Variant?.Contains(w, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (i.Location?.Contains(w, StringComparison.OrdinalIgnoreCase) ?? false)));
            }

            return Sort switch
            {
                "name" => [.. items.OrderBy(static i => i.Name, StringComparer.OrdinalIgnoreCase)],
                "added" => [.. items.OrderByDescending(static i => i.AddedAt).ThenByDescending(static i => i.Id)],
                "platform" => [.. items.OrderBy(static i => IndexOf(i.PlatformKey)).ThenBy(static i => i.Name, StringComparer.OrdinalIgnoreCase)],
                "gain" => [.. items.OrderByDescending(static i => i.Value is { } v && i.PaidPrice is { } p ? v - p : decimal.MinValue).ThenBy(static i => i.Name)],
                "year" => [.. items.OrderBy(static i => i.Year ?? int.MaxValue).ThenBy(static i => i.Name)],
                _ => [.. items.OrderByDescending(static i => i.Value ?? -1m).ThenBy(static i => i.Name, StringComparer.OrdinalIgnoreCase)],
            };
        }
    }

    /// <summary>Gets the platforms the tab has, in the list's order, with how many items each.</summary>
    public List<(Platform Platform, int Count)> PlatformsInTab =>
        [.. InTab.GroupBy(static i => i.PlatformKey).Select(static g => (Platforms.Get(g.Key), g.Count())).OrderBy(static p => IndexOf(p.Item1.Key))];

    /// <summary>The address of this page with one filter changed (the others kept).</summary>
    /// <param name="kind">The kind ("" for all; null keeps it).</param>
    /// <param name="platform">The platform ("" for all; null keeps it).</param>
    /// <param name="sort">The order (null keeps it).</param>
    /// <param name="view">The view (null keeps it).</param>
    /// <returns>The address.</returns>
    public string Link(string? kind = null, string? platform = null, string? sort = null, string? view = null)
    {
        var parts = new List<string>();
        var k = kind ?? Kind?.ToString().ToLowerInvariant();
        var p = platform ?? Platform;
        var s = sort ?? Sort;
        var v = view ?? View;
        if (!string.IsNullOrEmpty(k))
        {
            parts.Add("kind=" + Uri.EscapeDataString(k));
        }

        if (!string.IsNullOrEmpty(p))
        {
            parts.Add("platform=" + Uri.EscapeDataString(p));
        }

        if (s != "value")
        {
            parts.Add("sort=" + Uri.EscapeDataString(s));
        }

        if (v != (IsWishlist ? "grid" : "shelf"))
        {
            parts.Add("view=" + Uri.EscapeDataString(v));
        }

        if (!string.IsNullOrWhiteSpace(Query))
        {
            parts.Add("q=" + Uri.EscapeDataString(Query));
        }

        var path = IsWishlist ? "/wishlist" : "/collection";
        return parts.Count == 0 ? path : path + "?" + string.Join("&", parts);
    }

    private static int IndexOf(string key)
    {
        for (var i = 0; i < Platforms.All.Count; i++)
        {
            if (Platforms.All[i].Key == key)
            {
                return i;
            }
        }

        return int.MaxValue;
    }
}

/// <summary>An item's page.</summary>
public sealed class ItemPageModel : AppPageModel
{
    /// <summary>Gets or sets the data.</summary>
    public ItemDetailDTO Detail { get; set; } = new();

    /// <summary>Gets or sets a value indicating whether the edit form opens at once (just added, or ?edit).</summary>
    public bool Editing { get; set; }

    /// <summary>Gets or sets a value indicating whether the item was just added (a note at the top).</summary>
    public bool JustAdded { get; set; }
}

/// <summary>Adding something: search the catalog (or scan a barcode), then the form.</summary>
public sealed class AddPageModel : AppPageModel
{
    /// <summary>Gets or sets where the catalog comes from (none: everything by hand).</summary>
    public CatalogSource Source { get; set; } = CatalogSource.Igdb;

    /// <summary>Gets or sets a value indicating whether the price guide is on (the barcode needs it).</summary>
    public bool PricesEnabled { get; set; }

    /// <summary>Gets or sets the text to search with at once (from the top bar, or a barcode).</summary>
    public string? Query { get; set; }

    /// <summary>Gets or sets the platform to search on at once.</summary>
    public string? Platform { get; set; }

    /// <summary>Gets or sets a value indicating whether it goes to the wishlist.</summary>
    public bool Wishlist { get; set; }

    /// <summary>Gets or sets how: search, photo or shop.</summary>
    public string Mode { get; set; } = "search";

    /// <summary>Gets or sets a value indicating whether photos can be read (a Gemini key is set).</summary>
    public bool AiEnabled { get; set; }
}

/// <summary>The sets worth finishing.</summary>
public sealed class SetsPageModel : AppPageModel
{
    /// <summary>Gets or sets the data.</summary>
    public SetsDTO Data { get; set; } = new();
}

/// <summary>Settings.</summary>
public sealed class SettingsPageModel : AppPageModel
{
    /// <summary>Gets or sets the signed-in account's id.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the account has a password (else it signs in with Discord only).</summary>
    public bool HasPassword { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether "Sign in with Discord" is on.</summary>
    public bool DiscordEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether a Discord account is linked.</summary>
    public bool DiscordLinked { get; set; }

    /// <summary>Gets or sets the linked Discord account's name.</summary>
    public string? DiscordName { get; set; }

    /// <summary>Gets or sets what just happened with Discord, for a note.</summary>
    public string? DiscordNote { get; set; }

    /// <summary>Gets or sets the health of the WebApi (the catalog and the price guide).</summary>
    public HealthDTO? Health { get; set; }

    /// <summary>Gets or sets every account (admins).</summary>
    public List<UserDTO> Users { get; set; } = [];
}

/// <summary>Add → Import list: the text, and once checked, what each line will add.</summary>
public sealed class ImportPageModel : AppPageModel
{
    /// <summary>Gets or sets the text pasted.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets where the catalog comes from (none: no covers).</summary>
    public CatalogSource Source { get; set; } = CatalogSource.Igdb;

    /// <summary>Gets or sets the lines, once checked (null: not checked yet).</summary>
    public List<ImportRow>? Rows { get; set; }
}

/// <summary>A line of the list, checked.</summary>
public sealed class ImportRow
{
    /// <summary>Gets or sets the line.</summary>
    public Collectbl.Website.Helpers.ImportLine Line { get; set; } = new();

    /// <summary>Gets or sets the catalog's games for it (games only).</summary>
    public List<CatalogGameDTO> Candidates { get; set; } = [];

    /// <summary>Gets or sets the candidate picked (-1: added by hand, without a cover).</summary>
    public int Pick { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether the pick is a sure match (the same words).</summary>
    public bool Sure { get; set; }

    /// <summary>Gets or sets why the catalog has nothing for it, when it didn't answer.</summary>
    public string? Problem { get; set; }

    /// <summary>Gets or sets a value indicating whether it's already on the shelf (then it isn't ticked).</summary>
    public bool Have { get; set; }
}

/// <summary>Add → Find covers: the games without a cover, each with the catalog's games to pick from.</summary>
public sealed class CoversPageModel : AppPageModel
{
    /// <summary>Gets or sets where the catalog comes from (none: nothing to look up).</summary>
    public CatalogSource Source { get; set; } = CatalogSource.Igdb;

    /// <summary>Gets or sets the games without a cover.</summary>
    public List<CoverRow> Rows { get; set; } = [];
}

/// <summary>A game without a cover, and what the catalog found for it.</summary>
public sealed class CoverRow
{
    /// <summary>Gets or sets the item.</summary>
    public ItemDTO Item { get; set; } = new();

    /// <summary>Gets or sets the catalog's games for it.</summary>
    public List<CatalogGameDTO> Candidates { get; set; } = [];

    /// <summary>Gets or sets the candidate picked (-1: leave it as it is).</summary>
    public int Pick { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether the pick is a sure match.</summary>
    public bool Sure { get; set; }

    /// <summary>Gets or sets why the catalog has nothing for it, when it didn't answer.</summary>
    public string? Problem { get; set; }
}

/// <summary>The catalog picker of a line of Import or Find covers: the games found, and a box to search other words.</summary>
/// <param name="Field">The select's name ("pick12").</param>
/// <param name="Platform">The platform's key, to search on.</param>
/// <param name="Candidates">The games found.</param>
/// <param name="Pick">The one picked (-1: the last option).</param>
/// <param name="Query">The words searched.</param>
/// <param name="LeaveLabel">The last option's label (add by hand, or leave as it is).</param>
/// <param name="NeedCover">Whether only games with a cover are offered.</param>
public sealed record CatalogPickerView(string Field, string Platform, List<CatalogGameDTO> Candidates, int Pick, string Query, string LeaveLabel, bool NeedCover);

/// <summary>Check the values: every item with its flags.</summary>
public sealed class ValueCheckPageModel : AppPageModel
{
    /// <summary>Gets or sets the listings the guide isn't sure of.</summary>
    public QuestionsDTO Questions { get; set; } = new();

    /// <summary>Gets or sets a value indicating whether the price guide is on.</summary>
    public bool PricesEnabled { get; set; }

    /// <summary>Gets or sets the rows, the ones to look at first.</summary>
    public List<Collectbl.Website.Helpers.ValueRow> Rows { get; set; } = [];

    /// <summary>Gets or sets the flagged rows as plain text.</summary>
    public string Text { get; set; } = string.Empty;
}
