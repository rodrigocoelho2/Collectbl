using Collectbl.Library.Enums;

namespace Collectbl.Library.Items;

/// <summary>
/// How complete a copy is and what that makes it worth, from the parts it has. Shared by the WebApi (the values) and
/// the Website (the labels), so both always agree.
/// </summary>
public static class Copies
{
    /// <summary>
    /// How complete a copy is.
    /// </summary>
    /// <param name="hasItem">The cartridge, disc or console itself.</param>
    /// <param name="hasBox">The box.</param>
    /// <param name="hasManual">The manual.</param>
    /// <param name="isSealed">Still sealed (implies all of them).</param>
    /// <returns>The completeness.</returns>
    public static Completeness Of(bool hasItem, bool hasBox, bool hasManual, bool isSealed)
    {
        if (isSealed)
        {
            return Completeness.Sealed;
        }

        if (!hasItem)
        {
            return hasBox || hasManual ? Completeness.PartsOnly : Completeness.Unknown;
        }

        return (hasBox, hasManual) switch
        {
            (true, true) => Completeness.Complete,
            (true, false) => Completeness.Boxed,
            _ => Completeness.Loose,
        };
    }

    /// <summary>
    /// What a copy is worth by the price guide: loose and complete-in-box as quoted; boxed without the manual halfway
    /// between them; sealed as new. Null when the guide has no price for it (or the copy has no cartridge, disc or console).
    /// </summary>
    /// <param name="completeness">How complete the copy is.</param>
    /// <param name="loose">The guide's loose price.</param>
    /// <param name="complete">The guide's complete-in-box price.</param>
    /// <param name="sealedPrice">The guide's new price.</param>
    /// <returns>The value, rounded to cents, or null.</returns>
    public static decimal? Value(Completeness completeness, decimal? loose, decimal? complete, decimal? sealedPrice)
    {
        var value = completeness switch
        {
            Completeness.Loose => loose,
            Completeness.Complete => complete,
            Completeness.Sealed => sealedPrice,
            Completeness.Boxed => (loose, complete) switch
            {
                ({ } l, { } c) when c >= l => l + ((c - l) / 2m),
                ({ } l, _) => l,
                (null, { } c) => c * 0.7m,
                _ => null,
            },
            _ => null,
        };
        return value is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : null;
    }

    /// <summary>The guide price a completeness is read from (Boxed reads both Loose and Complete).</summary>
    /// <param name="completeness">The completeness.</param>
    /// <returns>The tier, or null when none applies.</returns>
    public static PriceTier? Tier(Completeness completeness) => completeness switch
    {
        Completeness.Loose => PriceTier.Loose,
        Completeness.Boxed or Completeness.Complete => PriceTier.Complete,
        Completeness.Sealed => PriceTier.Sealed,
        _ => null,
    };

    /// <summary>The short label of a completeness, as the cover badges show it.</summary>
    /// <param name="completeness">The completeness.</param>
    /// <returns>LOOSE, BOXED, CIB, SEALED, PARTS or an empty string.</returns>
    public static string Badge(Completeness completeness) => completeness switch
    {
        Completeness.Loose => "LOOSE",
        Completeness.Boxed => "BOXED",
        Completeness.Complete => "CIB",
        Completeness.Sealed => "SEALED",
        Completeness.PartsOnly => "PARTS",
        _ => string.Empty,
    };

    /// <summary>The words for a completeness.</summary>
    /// <param name="completeness">The completeness.</param>
    /// <returns>"Complete in box", "Loose"…</returns>
    public static string Label(Completeness completeness) => completeness switch
    {
        Completeness.Loose => "Loose",
        Completeness.Boxed => "Boxed, no manual",
        Completeness.Complete => "Complete in box",
        Completeness.Sealed => "New, sealed",
        Completeness.PartsOnly => "Box or manual only",
        _ => "Nothing ticked yet",
    };

    /// <summary>The words for a guide tier.</summary>
    /// <param name="tier">The tier.</param>
    /// <returns>"Loose", "Complete in box", "New / sealed".</returns>
    public static string Label(PriceTier tier) => tier switch
    {
        PriceTier.Loose => "Loose",
        PriceTier.Complete => "Complete in box",
        _ => "New / sealed",
    };

    /// <summary>The words for a condition.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>"Very good"…</returns>
    public static string Label(ItemCondition condition) => condition switch
    {
        ItemCondition.Mint => "Mint",
        ItemCondition.VeryGood => "Very good",
        ItemCondition.Good => "Good",
        ItemCondition.Fair => "Fair",
        _ => "Poor",
    };

    /// <summary>The words for a region.</summary>
    /// <param name="region">The region.</param>
    /// <returns>"PAL", "NTSC-U"…</returns>
    public static string Label(Region region) => region switch
    {
        Region.Pal => "PAL",
        Region.NtscU => "NTSC-U",
        Region.NtscJ => "NTSC-J",
        _ => "Other",
    };

    /// <summary>What the part that holds the game is called on a platform ("Cartridge", "Disc", "Console").</summary>
    /// <param name="kind">What the item is.</param>
    /// <param name="media">The platform's media (cartridge, disc, card).</param>
    /// <returns>The word.</returns>
    public static string ItemPart(ItemKind kind, string media) => kind switch
    {
        ItemKind.Console => "Console",
        ItemKind.Accessory or ItemKind.Other => "The item itself",
        _ => media switch
        {
            "disc" => "Disc",
            "card" => "Game card",
            _ => "Cartridge",
        },
    };

    /// <summary>How many listings the price of a copy comes from.</summary>
    /// <param name="completeness">What the copy has.</param>
    /// <param name="loose">Loose listings.</param>
    /// <param name="complete">Complete listings.</param>
    /// <param name="sealedCount">Sealed listings.</param>
    /// <returns>The count.</returns>
    public static int Listings(Completeness completeness, int loose, int complete, int sealedCount) => completeness switch
    {
        Completeness.Loose => loose,
        Completeness.Complete => complete,
        Completeness.Sealed => sealedCount,
        Completeness.Boxed => loose + complete,
        _ => 0,
    };

    /// <summary>How much a price from that many listings can be trusted.</summary>
    /// <param name="listings">The count.</param>
    /// <returns>The trust.</returns>
    public static PriceTrust Trust(int listings) => listings switch
    {
        <= 0 => PriceTrust.None,
        < 4 => PriceTrust.Thin,
        < 8 => PriceTrust.Fair,
        _ => PriceTrust.Solid,
    };

    /// <summary>The words for a trust.</summary>
    /// <param name="trust">The trust.</param>
    /// <returns>"Solid price".</returns>
    public static string Label(PriceTrust trust) => trust switch
    {
        PriceTrust.Solid => "Solid price",
        PriceTrust.Fair => "Fair price",
        PriceTrust.Thin => "Thin price",
        _ => "No price yet",
    };
}
