using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Sdk.Models;

namespace Collectbl.Website.Model;

/// <summary>
/// The item form (adding, and editing on the item page). Prices come as typed ("9,80", "1.234,50", "€95") and are read
/// here; an empty box is no value.
/// </summary>
public sealed class ItemForm
{
    /// <summary>Gets or sets what it is.</summary>
    public ItemKind Kind { get; set; } = ItemKind.Game;

    /// <summary>Gets or sets IGDB's id (a game from the catalog).</summary>
    public int? IgdbId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the platform's key.</summary>
    public string? PlatformKey { get; set; }

    /// <summary>Gets or sets the region.</summary>
    public Region Region { get; set; } = Region.Pal;

    /// <summary>Gets or sets the edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets owned or wishlist.</summary>
    public ItemStatus Status { get; set; } = ItemStatus.Owned;

    /// <summary>Gets or sets a value indicating whether the cartridge, disc or console is there.</summary>
    public bool HasItem { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the box is there.</summary>
    public bool HasBox { get; set; }

    /// <summary>Gets or sets a value indicating whether the manual is there.</summary>
    public bool HasManual { get; set; }

    /// <summary>Gets or sets a value indicating whether the inserts are there.</summary>
    public bool HasExtras { get; set; }

    /// <summary>Gets or sets a value indicating whether it's sealed.</summary>
    public bool IsSealed { get; set; }

    /// <summary>Gets or sets the condition.</summary>
    public ItemCondition? Condition { get; set; }

    /// <summary>Gets or sets what was paid, as typed.</summary>
    public string? PaidPrice { get; set; }

    /// <summary>Gets or sets the day it was bought (yyyy-MM-dd).</summary>
    public string? PaidOn { get; set; }

    /// <summary>Gets or sets where it was bought.</summary>
    public string? BoughtFrom { get; set; }

    /// <summary>Gets or sets where it sits.</summary>
    public string? Location { get; set; }

    /// <summary>Gets or sets the notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the value the person gives it, as typed.</summary>
    public string? ManualValue { get; set; }

    /// <summary>Gets or sets the alert price, as typed.</summary>
    public string? TargetPrice { get; set; }

    /// <summary>
    /// The form of an item as it is now (for the edit form).
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The form.</returns>
    public static ItemForm From(ItemDTO item) => new()
    {
        Kind = item.Kind,
        IgdbId = item.IgdbId,
        Name = item.Name,
        PlatformKey = item.PlatformKey,
        Region = item.Region,
        Variant = item.Variant,
        CoverImageId = item.CoverImageId,
        Year = item.Year,
        Status = item.Status,
        HasItem = item.HasItem,
        HasBox = item.HasBox,
        HasManual = item.HasManual,
        HasExtras = item.HasExtras,
        IsSealed = item.IsSealed,
        Condition = item.Condition,
        PaidPrice = Helpers.Fmt.Input(item.PaidPrice),
        PaidOn = item.PaidOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        BoughtFrom = item.BoughtFrom,
        Location = item.Location,
        Notes = item.Notes,
        ManualValue = Helpers.Fmt.Input(item.ManualValue),
        TargetPrice = Helpers.Fmt.Input(item.TargetPrice),
    };

    /// <summary>
    /// Reads a price as people type it: "9.80", "9,80", "1.234,50", "1,234.50", "€ 95". A price that can't be read is
    /// sent as -1, which the WebApi refuses with a clear message.
    /// </summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The price, or null for an empty box.</returns>
    public static decimal? ReadPrice(string? text)
    {
        var raw = new string((text ?? string.Empty).Where(static c => char.IsAsciiDigit(c) || c is '.' or ',' or '-').ToArray());
        if (raw.Length == 0)
        {
            return null;
        }

        var lastDot = raw.LastIndexOf('.');
        var lastComma = raw.LastIndexOf(',');
        var decimalMark = lastDot > lastComma ? '.' : ',';
        var decimals = raw.Length - Math.Max(lastDot, lastComma) - 1;

        // "1.234" or "1,234" with three digits after the only mark is a thousands separator.
        if ((lastDot < 0) != (lastComma < 0) && decimals == 3 && raw.Count(static c => c is '.' or ',') == 1)
        {
            raw = raw.Replace(".", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal);
        }
        else
        {
            var thousands = decimalMark == '.' ? "," : ".";
            raw = raw.Replace(thousands, string.Empty, StringComparison.Ordinal).Replace(decimalMark, '.');
        }

        return decimal.TryParse(raw, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
            ? Math.Round(value, 2, MidpointRounding.AwayFromZero)
            : -1m;
    }

    /// <summary>
    /// What the WebApi gets.
    /// </summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item (null: a new one).</param>
    /// <returns>The request.</returns>
    public ItemSaveRequest ToRequest(string userId, long? itemId) => new()
    {
        UserId = userId,
        ItemId = itemId,
        Kind = Kind,
        IgdbId = IgdbId,
        Name = Name,
        PlatformKey = PlatformKey,
        Region = Region,
        Variant = Variant,
        CoverImageId = CoverImageId,
        Year = Year,
        Status = Status,
        HasItem = HasItem,
        HasBox = HasBox,
        HasManual = HasManual,
        HasExtras = HasExtras,
        IsSealed = IsSealed,
        Condition = Condition,
        PaidPrice = ReadPrice(PaidPrice),
        PaidOn = DateOnly.TryParseExact(PaidOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null,
        BoughtFrom = BoughtFrom,
        Location = Location,
        Notes = Notes,
        ManualValue = ReadPrice(ManualValue),
        TargetPrice = ReadPrice(TargetPrice),
    };
}

/// <summary>The add form's page.</summary>
public sealed class NewItemPageModel : AppPageModel
{
    /// <summary>Gets or sets the form.</summary>
    public ItemForm Form { get; set; } = new();
}
