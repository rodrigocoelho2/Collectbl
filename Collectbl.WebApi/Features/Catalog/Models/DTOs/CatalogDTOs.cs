using Collectbl.Library.Enums;

namespace Collectbl.WebApi.Features.Catalog.Models.DTOs;

/// <summary>A game found in the catalog.</summary>
public sealed class CatalogGameDTO
{
    /// <summary>Gets or sets IGDB's id.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets the platforms it came out on (keys of Collectbl.Library.Platforms).</summary>
    public List<string> Platforms { get; set; } = [];
}

/// <summary>What a catalog search found.</summary>
public sealed class CatalogSearchDTO
{
    /// <summary>Gets or sets where the games come from.</summary>
    public CatalogSource Source { get; set; }

    /// <summary>Gets or sets the games, best match first.</summary>
    public List<CatalogGameDTO> Games { get; set; } = [];

    /// <summary>Gets or sets why the catalog couldn't be searched (null: it could).</summary>
    public string? Problem { get; set; }
}

/// <summary>What a barcode is, as far as eBay's listings tell.</summary>
public sealed class BarcodeDTO
{
    /// <summary>Gets or sets the digits read.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether any listing had it.</summary>
    public bool Found { get; set; }

    /// <summary>Gets or sets the title of the first listing.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets the words to search the catalog with (the title without the platform, region and condition).</summary>
    public string? Query { get; set; }

    /// <summary>Gets or sets the platform the listings name (null: none, or several).</summary>
    public string? PlatformKey { get; set; }
}

/// <summary>A photo of games.</summary>
public sealed class ShelfRequest
{
    /// <summary>Gets or sets the photo, in base64.</summary>
    public string? Image { get; set; }

    /// <summary>Gets or sets its type (image/jpeg, image/png, image/webp).</summary>
    public string? MimeType { get; set; }
}

/// <summary>Something recognised in a photo.</summary>
public sealed class ShelfGameDTO
{
    /// <summary>Gets or sets its name.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets its platform (null: it couldn't tell).</summary>
    public string? PlatformKey { get; set; }

    /// <summary>Gets or sets what it is.</summary>
    public ItemKind Kind { get; set; }

    /// <summary>Gets or sets a value indicating whether the box is there.</summary>
    public bool HasBox { get; set; }

    /// <summary>Gets or sets a value indicating whether it was easy to read (else it's a guess).</summary>
    public bool Sure { get; set; }
}

/// <summary>What was recognised in a photo.</summary>
public sealed class ShelfDTO
{
    /// <summary>Gets or sets the things, from left to right and top to bottom.</summary>
    public List<ShelfGameDTO> Games { get; set; } = [];

    /// <summary>Gets or sets what went wrong, when something did.</summary>
    public string? Problem { get; set; }
}
