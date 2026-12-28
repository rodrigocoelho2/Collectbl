namespace Collectbl.WebApi.Features.Prices.Models.Entities;

/// <summary>
/// A listing kept for a product (dbo.ProductListing).
/// </summary>
public sealed class ListingRow
{
    /// <summary>Gets or sets the product.</summary>
    public int ProductID { get; set; }

    /// <summary>Gets or sets eBay's item id.</summary>
    public string ListingID { get; set; } = string.Empty;

    /// <summary>Gets or sets the eBay site it was found on.</summary>
    public string Site { get; set; } = string.Empty;

    /// <summary>Gets or sets the title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the asking price.</summary>
    public decimal Price { get; set; }

    /// <summary>Gets or sets eBay's condition id.</summary>
    public int? ConditionID { get; set; }

    /// <summary>Gets or sets its page.</summary>
    public string? Url { get; set; }

    /// <summary>Gets or sets the price it's about (PriceTier; null: none).</summary>
    public byte? Tier { get; set; }

    /// <summary>Gets or sets what the guide did with it (ListingState).</summary>
    public byte State { get; set; }

    /// <summary>Gets or sets why it doesn't count.</summary>
    public string? Reason { get; set; }

    /// <summary>Gets or sets what a person said about it (ListingVerdict).</summary>
    public byte Verdict { get; set; }

    /// <summary>Gets or sets when it was first seen (UTC).</summary>
    public DateTime FirstSeen { get; set; }

    /// <summary>Gets or sets when it was last seen for sale (UTC).</summary>
    public DateTime LastSeen { get; set; }

    /// <summary>Gets or sets when it was no longer for sale (UTC; null: it still is).</summary>
    public DateTime? GoneAt { get; set; }
}
