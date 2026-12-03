using Collectbl.Sdk.Models;

namespace Collectbl.Website.Model;

/// <summary>What the cover partial (Views/Shared/_Cover.cshtml) draws.</summary>
/// <param name="Item">The item.</param>
/// <param name="Big">A big cover (the item page): the sharper image.</param>
/// <param name="Eager">Load at once (above the fold).</param>
/// <param name="ShowBadge">Show the completeness badge.</param>
/// <param name="Css">Extra classes.</param>
public sealed record CoverView(ItemDTO Item, bool Big = false, bool Eager = false, bool ShowBadge = true, string? Css = null);
