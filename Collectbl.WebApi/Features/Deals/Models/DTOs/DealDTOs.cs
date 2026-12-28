using Collectbl.Library.Enums;

namespace Collectbl.WebApi.Features.Deals.Models.DTOs;

/// <summary>Something seen in a shop.</summary>
public sealed class DealRequest
{
    /// <summary>Gets or sets the account id.</summary>
    public string? UserId { get; set; }

    /// <summary>Gets or sets what it is.</summary>
    public ItemKind Kind { get; set; } = ItemKind.Game;

    /// <summary>Gets or sets IGDB's id, for a game from the catalog.</summary>
    public int? IgdbId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the platform.</summary>
    public string? PlatformKey { get; set; }

    /// <summary>Gets or sets the region.</summary>
    public Region Region { get; set; } = Region.Pal;

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public int? Year { get; set; }
}

/// <summary>What something usually goes for, in one condition.</summary>
public sealed class DealPriceDTO
{
    /// <summary>Gets or sets loose, complete or sealed.</summary>
    public PriceTier Tier { get; set; }

    /// <summary>Gets or sets the middle price.</summary>
    public decimal Price { get; set; }

    /// <summary>Gets or sets where the cheap quarter ends.</summary>
    public decimal Low { get; set; }

    /// <summary>Gets or sets where the dear quarter starts.</summary>
    public decimal High { get; set; }

    /// <summary>Gets or sets from how many listings.</summary>
    public int Count { get; set; }

    /// <summary>Gets or sets how much the price can be trusted.</summary>
    public PriceTrust Trust { get; set; }
}

/// <summary>What to know before paying for something in a shop.</summary>
public sealed class DealDTO
{
    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the platform.</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the cover.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets what it goes for loose, complete and sealed (only the ones known).</summary>
    public List<DealPriceDTO> Prices { get; set; } = [];

    /// <summary>Gets or sets the copy already owned, when there is one.</summary>
    public long? OwnedItemId { get; set; }

    /// <summary>Gets or sets how complete that copy is.</summary>
    public Completeness? OwnedCompleteness { get; set; }

    /// <summary>Gets or sets the wishlist entry, when there is one.</summary>
    public long? WishlistItemId { get; set; }

    /// <summary>Gets or sets the price it would be bought at, from the wishlist.</summary>
    public decimal? TargetPrice { get; set; }

    /// <summary>Gets or sets the set it would help finish.</summary>
    public string? SetName { get; set; }

    /// <summary>Gets or sets how many games of that set are owned.</summary>
    public int SetHave { get; set; }

    /// <summary>Gets or sets how many games that set has.</summary>
    public int SetTotal { get; set; }

    /// <summary>Gets or sets why there's no price (null: there is).</summary>
    public string? Problem { get; set; }
}
