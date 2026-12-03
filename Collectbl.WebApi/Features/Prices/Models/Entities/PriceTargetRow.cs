namespace Collectbl.WebApi.Features.Prices.Models.Entities;

/// <summary>
/// A product the price guide checks (dbo.PriceTargets, dbo.ProductGet).
/// </summary>
public sealed class PriceTargetRow
{
    /// <summary>Gets or sets the product's id.</summary>
    public int ProductID { get; set; }

    /// <summary>Gets or sets the product's key.</summary>
    public string ProductKey { get; set; } = string.Empty;

    /// <summary>Gets or sets what it is (ItemKind).</summary>
    public byte Kind { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the platform's key.</summary>
    public string PlatformKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the region (Region).</summary>
    public byte Region { get; set; }

    /// <summary>Gets or sets the edition or colour.</summary>
    public string? Variant { get; set; }

    /// <summary>Gets or sets the words typed for the search (null: worked out from the name).</summary>
    public string? SearchQuery { get; set; }

    /// <summary>Gets or sets the last check (UTC; null: never).</summary>
    public DateTime? CheckedAt { get; set; }
}

/// <summary>
/// One day of a product's price history (dbo.ProductPriceHistory).
/// </summary>
public sealed class PriceDayRow
{
    /// <summary>Gets or sets the day.</summary>
    public DateTime Day { get; set; }

    /// <summary>Gets or sets the loose price that day.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets the complete-in-box price that day.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets the sealed price that day.</summary>
    public decimal? Sealed { get; set; }
}
