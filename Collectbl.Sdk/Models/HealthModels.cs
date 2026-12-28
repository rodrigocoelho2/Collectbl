using Collectbl.Library.Enums;

namespace Collectbl.Sdk.Models;

/// <summary>Whether the WebApi and its database answer, which catalog is in use and whether the price guide is on.</summary>
public sealed class HealthDTO
{
    /// <summary>Gets or sets a value indicating whether everything works.</summary>
    public bool Ok { get; set; }

    /// <summary>Gets or sets the catalog in use (IGDB, or none).</summary>
    public CatalogSource Source { get; set; }

    /// <summary>Gets or sets what went wrong, when something did.</summary>
    public string? Problem { get; set; }

    /// <summary>Gets or sets a value indicating whether the price guide is on (an eBay keyset is set).</summary>
    public bool PricesEnabled { get; set; }

    /// <summary>Gets or sets the eBay sites the price guide reads.</summary>
    public List<string> Sites { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether photos can be read (a Gemini key is set).</summary>
    public bool AiEnabled { get; set; }
}
