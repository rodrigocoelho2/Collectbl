using Collectbl.Library.Enums;

namespace Collectbl.WebApi.Features.Sets.Models.DTOs;

/// <summary>A game of a set.</summary>
public sealed class SetGameDTO
{
    /// <summary>Gets or sets its key in the set.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets its name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets its short name.</summary>
    public string Short { get; set; } = string.Empty;

    /// <summary>Gets or sets its platform.</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the item that is it, when it's owned or on the wishlist.</summary>
    public long? ItemId { get; set; }

    /// <summary>Gets or sets a value indicating whether it's owned.</summary>
    public bool Owned { get; set; }

    /// <summary>Gets or sets a value indicating whether it's on the wishlist.</summary>
    public bool Wishlisted { get; set; }

    /// <summary>Gets or sets IGDB's id.</summary>
    public int? IgdbId { get; set; }

    /// <summary>Gets or sets its cover.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets what it's worth (owned) or costs (missing), when known.</summary>
    public decimal? Price { get; set; }
}

/// <summary>A set and how far along it is.</summary>
public sealed class SetDTO
{
    /// <summary>Gets or sets its key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets its name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets how many of its games are owned.</summary>
    public int Have { get; set; }

    /// <summary>Gets or sets what the owned ones are worth.</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets what the missing ones cost (the ones with a price).</summary>
    public decimal ToFinish { get; set; }

    /// <summary>Gets or sets how many missing ones have no price yet.</summary>
    public int Unpriced { get; set; }

    /// <summary>Gets or sets which price the missing ones are at: as the owned copies mostly are.</summary>
    public PriceTier Tier { get; set; }

    /// <summary>Gets or sets its games, in the order they came out.</summary>
    public List<SetGameDTO> Games { get; set; } = [];
}

/// <summary>The sets an account has at least one game of.</summary>
public sealed class SetsDTO
{
    /// <summary>Gets or sets the sets, the closest to done first.</summary>
    public List<SetDTO> Sets { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether covers and prices of missing games are being looked up right now.</summary>
    public bool Checking { get; set; }
}
