using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Sdk.Models;

namespace Collectbl.Website.Model;

/// <summary>What the 3D piece (Views/Shared/_Piece.cshtml) draws: a cartridge, a disc, a console, or its box, opened or not.</summary>
/// <param name="Shape">cart, disc, handheld, home or thing.</param>
/// <param name="Name">The name on it.</param>
/// <param name="Colour">Its colour (the platform's; the page scripts take the cover's).</param>
/// <param name="CoverImageId">The cover's IGDB image id.</param>
public sealed record PieceView(string Shape, string Name, string Colour, string? CoverImageId)
{
    /// <summary>Gets a value indicating whether the thing itself is there.</summary>
    public bool HasItem { get; init; } = true;

    /// <summary>Gets a value indicating whether the box is there.</summary>
    public bool HasBox { get; init; }

    /// <summary>Gets a value indicating whether the manual is there.</summary>
    public bool HasManual { get; init; }

    /// <summary>Gets a value indicating whether it's still sealed.</summary>
    public bool IsSealed { get; init; }

    /// <summary>Gets a value indicating whether a missing box is drawn as a dashed outline.</summary>
    public bool Ghost { get; init; }

    /// <summary>Gets a value indicating whether the cover loads at once.</summary>
    public bool Eager { get; init; }

    /// <summary>Gets the item, so it flies from page to page.</summary>
    public long? ItemId { get; init; }

    /// <summary>The piece of an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="ghost">Draw a missing box as an outline.</param>
    /// <param name="eager">Load the cover at once.</param>
    /// <returns>The piece.</returns>
    public static PieceView Of(ItemDTO item, bool ghost = false, bool eager = false)
    {
        var platform = Platforms.Get(item.PlatformKey);
        return new PieceView(ShapeOf(item.Kind, platform), item.Kind == ItemKind.Console ? platform.Short : item.Name, platform.Colour, item.CoverImageId)
        {
            HasItem = item.HasItem,
            HasBox = item.HasBox,
            HasManual = item.HasManual,
            IsSealed = item.IsSealed,
            Ghost = ghost,
            Eager = eager,
            ItemId = item.Id,
        };
    }

    /// <summary>The shape of a thing.</summary>
    /// <param name="kind">What it is.</param>
    /// <param name="platform">Its platform.</param>
    /// <returns>cart, disc, handheld, home or thing.</returns>
    public static string ShapeOf(ItemKind kind, Platform platform) => kind switch
    {
        ItemKind.Game => platform.Media == "disc" ? "disc" : "cart",
        ItemKind.Console => platform.Handheld ? "handheld" : "home",
        _ => "thing",
    };
}
