namespace Collectbl.WebApi.Features.Items.Models.Entities;

/// <summary>
/// An item with its product and its price guide (dbo.ItemList, dbo.ItemGet).
/// </summary>
public sealed class ItemRow
{
    /// <summary>Gets or sets the item's id.</summary>
    public long ItemID { get; set; }

    /// <summary>Gets or sets the product's id.</summary>
    public int ProductID { get; set; }

    /// <summary>Gets or sets owned, wishlist or sold (ItemStatus).</summary>
    public byte Status { get; set; }

    /// <summary>Gets or sets a value indicating whether the cartridge, disc or console is there.</summary>
    public bool HasItem { get; set; }

    /// <summary>Gets or sets a value indicating whether the box is there.</summary>
    public bool HasBox { get; set; }

    /// <summary>Gets or sets a value indicating whether the manual is there.</summary>
    public bool HasManual { get; set; }

    /// <summary>Gets or sets a value indicating whether the inserts, poster or map are there.</summary>
    public bool HasExtras { get; set; }

    /// <summary>Gets or sets a value indicating whether it's still sealed.</summary>
    public bool IsSealed { get; set; }

    /// <summary>Gets or sets the condition (ItemCondition; null: not said).</summary>
    public byte? Condition { get; set; }

    /// <summary>Gets or sets what was paid.</summary>
    public decimal? PaidPrice { get; set; }

    /// <summary>Gets or sets the day it was bought.</summary>
    public DateTime? PaidOn { get; set; }

    /// <summary>Gets or sets where it was bought.</summary>
    public string? BoughtFrom { get; set; }

    /// <summary>Gets or sets where it sits.</summary>
    public string? Location { get; set; }

    /// <summary>Gets or sets the notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the value the person gives it (wins over the guide).</summary>
    public decimal? ManualValue { get; set; }

    /// <summary>Gets or sets the price a wishlisted thing would be bought at.</summary>
    public decimal? TargetPrice { get; set; }

    /// <summary>Gets or sets when it was added (UTC).</summary>
    public DateTime AddedAt { get; set; }

    /// <summary>Gets or sets when it last changed (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Gets or sets the product's key.</summary>
    public string ProductKey { get; set; } = string.Empty;

    /// <summary>Gets or sets what it is (ItemKind).</summary>
    public byte Kind { get; set; }

    /// <summary>Gets or sets IGDB's id of the game.</summary>
    public int? IgdbID { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the platform's key.</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the region (Region).</summary>
    public byte Region { get; set; }

    /// <summary>Gets or sets the edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageID { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public short? ReleaseYear { get; set; }

    /// <summary>Gets or sets the words typed for the price search.</summary>
    public string? SearchQuery { get; set; }

    /// <summary>Gets or sets the guide's loose price.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public short LooseCount { get; set; }

    /// <summary>Gets or sets the guide's complete-in-box price.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public short CompleteCount { get; set; }

    /// <summary>Gets or sets the guide's sealed price.</summary>
    public decimal? Sealed { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public short SealedCount { get; set; }

    /// <summary>Gets or sets the guide's currency.</summary>
    public string? Currency { get; set; }

    /// <summary>Gets or sets the last check (UTC).</summary>
    public DateTime? CheckedAt { get; set; }

    /// <summary>Gets or sets the last time prices were found (UTC).</summary>
    public DateTime? PricedAt { get; set; }

    /// <summary>Gets or sets why the last check failed.</summary>
    public string? Problem { get; set; }

    /// <summary>Gets or sets the sites searched (dbo.ItemGet only).</summary>
    public string? Marketplace { get; set; }

    /// <summary>Gets or sets the words searched (dbo.ItemGet only).</summary>
    public string? Query { get; set; }

    /// <summary>Gets or sets the listings used, as JSON (dbo.ItemGet only).</summary>
    public string? Listings { get; set; }

    /// <summary>Gets or sets the loose price on the day compared with.</summary>
    public decimal? LooseThen { get; set; }

    /// <summary>Gets or sets the complete price on the day compared with.</summary>
    public decimal? CompleteThen { get; set; }

    /// <summary>Gets or sets the sealed price on the day compared with.</summary>
    public decimal? SealedThen { get; set; }
}
