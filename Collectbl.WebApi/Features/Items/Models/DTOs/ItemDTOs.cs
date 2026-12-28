using Collectbl.Library.Enums;

namespace Collectbl.WebApi.Features.Items.Models.DTOs;

/// <summary>An item on the shelf or the wishlist, with its value.</summary>
public sealed class ItemDTO
{
    /// <summary>Gets or sets the item's id.</summary>
    public long Id { get; set; }

    /// <summary>Gets or sets the product's id (shared by everyone who has it).</summary>
    public int ProductId { get; set; }

    /// <summary>Gets or sets what it is.</summary>
    public ItemKind Kind { get; set; }

    /// <summary>Gets or sets owned, wishlist or sold.</summary>
    public ItemStatus Status { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the platform's key (Collectbl.Library.Platforms).</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the region.</summary>
    public Region Region { get; set; }

    /// <summary>Gets or sets the edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets IGDB's id of the game (null: added by hand).</summary>
    public int? IgdbId { get; set; }

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public int? Year { get; set; }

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

    /// <summary>Gets or sets how complete it is (from the parts).</summary>
    public Completeness Completeness { get; set; }

    /// <summary>Gets or sets the condition (null: not said).</summary>
    public ItemCondition? Condition { get; set; }

    /// <summary>Gets or sets what was paid.</summary>
    public decimal? PaidPrice { get; set; }

    /// <summary>Gets or sets the day it was bought.</summary>
    public DateOnly? PaidOn { get; set; }

    /// <summary>Gets or sets where it was bought.</summary>
    public string? BoughtFrom { get; set; }

    /// <summary>Gets or sets where it sits.</summary>
    public string? Location { get; set; }

    /// <summary>Gets or sets the notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the value the person typed (wins over the guide).</summary>
    public decimal? ManualValue { get; set; }

    /// <summary>Gets or sets the price a wishlisted thing would be bought at.</summary>
    public decimal? TargetPrice { get; set; }

    /// <summary>Gets or sets what it's worth (owned) or costs (wishlist): the typed value, else the guide's.</summary>
    public decimal? Value { get; set; }

    /// <summary>Gets or sets where the value comes from.</summary>
    public ValueSource ValueSource { get; set; }

    /// <summary>Gets or sets how the guide's price for this completeness moved in the last 30 days, in % (null: unknown).</summary>
    public decimal? Trend { get; set; }

    /// <summary>Gets or sets the guide's loose price.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public int LooseCount { get; set; }

    /// <summary>Gets or sets the guide's complete-in-box price.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public int CompleteCount { get; set; }

    /// <summary>Gets or sets the guide's new / sealed price.</summary>
    public decimal? Sealed { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public int SealedCount { get; set; }

    /// <summary>Gets or sets when eBay was last checked for it.</summary>
    public DateTimeOffset? CheckedAt { get; set; }

    /// <summary>Gets or sets why the last check failed (null: it worked, or never ran).</summary>
    public string? PriceProblem { get; set; }

    /// <summary>Gets or sets when it was added.</summary>
    public DateTimeOffset AddedAt { get; set; }
}

/// <summary>One day of a product's price guide.</summary>
public sealed class PriceDayDTO
{
    /// <summary>Gets or sets the day.</summary>
    public DateOnly Day { get; set; }

    /// <summary>Gets or sets the loose price.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets the complete-in-box price.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets the sealed price.</summary>
    public decimal? Sealed { get; set; }
}

/// <summary>A listing the price guide looked at, and what it did with it.</summary>
public sealed class ListingDTO
{
    /// <summary>Gets or sets eBay's item id.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the asking price.</summary>
    public decimal Price { get; set; }

    /// <summary>Gets or sets which price it is about (null: none, it isn't this product).</summary>
    public PriceTier? Tier { get; set; }

    /// <summary>Gets or sets the listing's page on eBay.</summary>
    public string? Url { get; set; }

    /// <summary>Gets or sets what the guide did with it.</summary>
    public ListingState State { get; set; }

    /// <summary>Gets or sets why it doesn't count, in plain words.</summary>
    public string? Reason { get; set; }

    /// <summary>Gets or sets what someone said about it.</summary>
    public ListingVerdict Verdict { get; set; }

    /// <summary>Gets or sets the day it was no longer for sale (null: it still is). A counted one that went was probably sold.</summary>
    public DateOnly? GoneOn { get; set; }
}

/// <summary>Everything the item page shows.</summary>
public sealed class ItemDetailDTO
{
    /// <summary>Gets or sets the item.</summary>
    public ItemDTO Item { get; set; } = new();

    /// <summary>Gets or sets the guide's price on every day it was checked (the last year), oldest first.</summary>
    public List<PriceDayDTO> History { get; set; } = [];

    /// <summary>Gets or sets the listings the guide looked at, cheapest first (the ones that went in the last 90 days too).</summary>
    public List<ListingDTO> Listings { get; set; } = [];

    /// <summary>Gets or sets the words eBay is searched with.</summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether those words were typed by someone (else they come from the name).</summary>
    public bool CustomQuery { get; set; }

    /// <summary>Gets or sets the eBay sites searched.</summary>
    public List<string> Sites { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether the price guide is on.</summary>
    public bool PricesEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether eBay is being checked right now (the prices may change in a moment).</summary>
    public bool Checking { get; set; }
}

/// <summary>Every item of an account.</summary>
public sealed class CollectionDTO
{
    /// <summary>Gets or sets the items (owned, wishlisted and sold), newest first.</summary>
    public List<ItemDTO> Items { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether the price guide is on.</summary>
    public bool PricesEnabled { get; set; }
}

/// <summary>A collection's value on a day.</summary>
public sealed class ValuePointDTO
{
    /// <summary>Gets or sets the day.</summary>
    public DateOnly Day { get; set; }

    /// <summary>Gets or sets what the collection was worth.</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets what had been paid for it.</summary>
    public decimal Paid { get; set; }
}

/// <summary>A platform's share of a collection.</summary>
public sealed class PlatformValueDTO
{
    /// <summary>Gets or sets the platform's key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets what its items are worth.</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets how many items.</summary>
    public int Count { get; set; }
}

/// <summary>The home page: the collection's value and what stands out.</summary>
public sealed class HomeDTO
{
    /// <summary>Gets or sets what the collection is worth now (owned items).</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets what was paid for the owned items (where it was said).</summary>
    public decimal Paid { get; set; }

    /// <summary>Gets or sets the value of the items whose price paid is known, minus what was paid for them.</summary>
    public decimal Gain { get; set; }

    /// <summary>Gets or sets what was paid for those items (the gain is measured against it).</summary>
    public decimal GainBase { get; set; }

    /// <summary>Gets or sets how many items are owned.</summary>
    public int Items { get; set; }

    /// <summary>Gets or sets how many of them are games.</summary>
    public int Games { get; set; }

    /// <summary>Gets or sets how many of them are consoles.</summary>
    public int Consoles { get; set; }

    /// <summary>Gets or sets how many are accessories or anything else.</summary>
    public int Extras { get; set; }

    /// <summary>Gets or sets how many games are complete in box or sealed.</summary>
    public int CompleteGames { get; set; }

    /// <summary>Gets or sets how many owned items have no value yet.</summary>
    public int Unpriced { get; set; }

    /// <summary>Gets or sets how many things are on the wishlist.</summary>
    public int Wishlist { get; set; }

    /// <summary>Gets or sets how many of them cost no more than their alert price now.</summary>
    public int WishlistUnderTarget { get; set; }

    /// <summary>Gets or sets the collection's value on every day it was kept (up to five years), oldest first.</summary>
    public List<ValuePointDTO> Points { get; set; } = [];

    /// <summary>Gets or sets each platform's share, most valuable first.</summary>
    public List<PlatformValueDTO> Platforms { get; set; } = [];

    /// <summary>Gets or sets the five most valuable owned items.</summary>
    public List<ItemDTO> Top { get; set; } = [];

    /// <summary>Gets or sets the last items added.</summary>
    public List<ItemDTO> Recent { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether the price guide is on.</summary>
    public bool PricesEnabled { get; set; }
}

/// <summary>Adds an item, or changes one.</summary>
public sealed class ItemSaveRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }

    /// <summary>Gets or sets the item to change (null: add a new one).</summary>
    public long? ItemId { get; set; }

    /// <summary>Gets or sets what it is.</summary>
    public ItemKind Kind { get; set; } = ItemKind.Game;

    /// <summary>Gets or sets IGDB's id, for a game picked from the catalog.</summary>
    public int? IgdbId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the platform's key.</summary>
    public string? PlatformKey { get; set; }

    /// <summary>Gets or sets the region.</summary>
    public Region Region { get; set; } = Region.Pal;

    /// <summary>Gets or sets the edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets the cover's IGDB image id (from the catalog).</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out (from the catalog).</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets owned, wishlist or sold.</summary>
    public ItemStatus Status { get; set; } = ItemStatus.Owned;

    /// <summary>Gets or sets a value indicating whether the cartridge, disc or console is there.</summary>
    public bool HasItem { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the box is there.</summary>
    public bool HasBox { get; set; }

    /// <summary>Gets or sets a value indicating whether the manual is there.</summary>
    public bool HasManual { get; set; }

    /// <summary>Gets or sets a value indicating whether the inserts, poster or map are there.</summary>
    public bool HasExtras { get; set; }

    /// <summary>Gets or sets a value indicating whether it's still sealed.</summary>
    public bool IsSealed { get; set; }

    /// <summary>Gets or sets the condition.</summary>
    public ItemCondition? Condition { get; set; }

    /// <summary>Gets or sets what was paid.</summary>
    public decimal? PaidPrice { get; set; }

    /// <summary>Gets or sets the day it was bought.</summary>
    public DateOnly? PaidOn { get; set; }

    /// <summary>Gets or sets where it was bought.</summary>
    public string? BoughtFrom { get; set; }

    /// <summary>Gets or sets where it sits.</summary>
    public string? Location { get; set; }

    /// <summary>Gets or sets the notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the value the person gives it (empty: the guide's).</summary>
    public decimal? ManualValue { get; set; }

    /// <summary>Gets or sets the price a wishlisted thing would be bought at.</summary>
    public decimal? TargetPrice { get; set; }
}

/// <summary>What a copy has.</summary>
public sealed class ItemPartsRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }

    /// <summary>Gets or sets the item.</summary>
    public long ItemId { get; set; }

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
}

/// <summary>Checks an item's price on eBay now, or with other search words.</summary>
public sealed class ItemPriceRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }

    /// <summary>Gets or sets the item.</summary>
    public long ItemId { get; set; }

    /// <summary>Gets or sets a value indicating whether the search words change (else only check again).</summary>
    public bool SetQuery { get; set; }

    /// <summary>Gets or sets the new search words (empty: back to the words from the name).</summary>
    public string? Query { get; set; }
}

/// <summary>Checks every price of an account on eBay now, in the background.</summary>
public sealed class ItemCheckRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }
}

/// <summary>What a check of every price started.</summary>
public sealed class ItemCheckDTO
{
    /// <summary>Gets or sets how many products are being checked (0: a check of this account is already running).</summary>
    public int Products { get; set; }

    /// <summary>Gets or sets a value indicating whether a check of this account was already running.</summary>
    public bool AlreadyRunning { get; set; }
}

/// <summary>Says whether a listing is the same thing as an item.</summary>
public sealed class ItemListingRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }

    /// <summary>Gets or sets the item.</summary>
    public long ItemId { get; set; }

    /// <summary>Gets or sets eBay's item id of the listing.</summary>
    public string? ListingId { get; set; }

    /// <summary>Gets or sets what it is (None takes back what was said).</summary>
    public ListingVerdict Verdict { get; set; }
}

/// <summary>A listing the guide isn't sure of, for Check.</summary>
public sealed class QuestionDTO
{
    /// <summary>Gets or sets the item it is about.</summary>
    public long ItemId { get; set; }

    /// <summary>Gets or sets the item's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the item's platform.</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the item's edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets the item's cover.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets what the item is.</summary>
    public ItemKind Kind { get; set; }

    /// <summary>Gets or sets how complete the copy is.</summary>
    public Completeness Completeness { get; set; }

    /// <summary>Gets or sets the listing.</summary>
    public ListingDTO Listing { get; set; } = new();

    /// <summary>Gets or sets what the item is worth now.</summary>
    public decimal? ValueNow { get; set; }

    /// <summary>Gets or sets what it would be worth if the listing counted.</summary>
    public decimal? ValueIf { get; set; }
}

/// <summary>What Check asks: the listings whose answer changes a value the most first.</summary>
public sealed class QuestionsDTO
{
    /// <summary>Gets or sets the questions.</summary>
    public List<QuestionDTO> Questions { get; set; } = [];

    /// <summary>Gets or sets how many more there are.</summary>
    public int More { get; set; }
}
