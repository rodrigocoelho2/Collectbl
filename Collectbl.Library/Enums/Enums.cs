namespace Collectbl.Library.Enums;

/// <summary>
/// The role of an account.
/// </summary>
public enum UserRole
{
    /// <summary>A regular account: its own collection and wishlist.</summary>
    User,

    /// <summary>The first account: can also delete other accounts.</summary>
    Admin,
}

/// <summary>
/// What a thing on the shelf is. Stored in the database: never renumber them.
/// </summary>
public enum ItemKind
{
    /// <summary>A game: a cartridge, a disc or a card.</summary>
    Game = 1,

    /// <summary>A console or a handheld.</summary>
    Console = 2,

    /// <summary>A controller, a memory card, a cable, a link cable…</summary>
    Accessory = 3,

    /// <summary>Anything else worth keeping (a guide, a poster, a figure).</summary>
    Other = 4,
}

/// <summary>
/// Whether a thing is on the shelf or still wanted. Stored in the database: never renumber them.
/// </summary>
public enum ItemStatus
{
    /// <summary>In the collection.</summary>
    Owned = 1,

    /// <summary>Wanted (the wishlist).</summary>
    Wishlist = 2,

    /// <summary>Sold or given away: kept for the history, not counted in the value.</summary>
    Sold = 3,
}

/// <summary>
/// How complete a copy is, worked out from what it has (the cartridge or disc, the box, the manual) and whether it is
/// still sealed. Not stored: it follows from the parts.
/// </summary>
public enum Completeness
{
    /// <summary>Nothing ticked yet.</summary>
    Unknown = 0,

    /// <summary>The cartridge, disc or console only (perhaps with the manual).</summary>
    Loose = 1,

    /// <summary>In its box, but without the manual.</summary>
    Boxed = 2,

    /// <summary>Complete in box (CIB): the thing, the box and the manual.</summary>
    Complete = 3,

    /// <summary>New, still sealed.</summary>
    Sealed = 4,

    /// <summary>Only the box or only the manual (no cartridge, disc or console).</summary>
    PartsOnly = 5,
}

/// <summary>
/// The three prices of the price guide, as collectors quote them.
/// </summary>
public enum PriceTier
{
    /// <summary>Cartridge, disc or console only.</summary>
    Loose = 1,

    /// <summary>Complete in box.</summary>
    Complete = 2,

    /// <summary>New, sealed.</summary>
    Sealed = 3,
}

/// <summary>
/// The shape a copy is in (what you'd write in a listing). Stored in the database: never renumber them.
/// </summary>
public enum ItemCondition
{
    /// <summary>Like new.</summary>
    Mint = 1,

    /// <summary>Very good: light signs of use.</summary>
    VeryGood = 2,

    /// <summary>Good: used, works well.</summary>
    Good = 3,

    /// <summary>Fair: worn, scuffed labels or a damaged box.</summary>
    Fair = 4,

    /// <summary>Poor: for parts or repair.</summary>
    Poor = 5,
}

/// <summary>
/// The region of a copy. Stored in the database: never renumber them.
/// </summary>
public enum Region
{
    /// <summary>Europe and Australia (PAL).</summary>
    Pal = 1,

    /// <summary>North America (NTSC-U).</summary>
    NtscU = 2,

    /// <summary>Japan (NTSC-J).</summary>
    NtscJ = 3,

    /// <summary>Anywhere else, or region free.</summary>
    Other = 4,
}

/// <summary>
/// Where the game catalog comes from.
/// </summary>
public enum CatalogSource
{
    /// <summary>IGDB (through a Twitch application): names, covers, release years.</summary>
    Igdb,

    /// <summary>No catalog: everything is added by hand.</summary>
    None,
}

/// <summary>
/// Where a value comes from.
/// </summary>
public enum ValueSource
{
    /// <summary>No value yet.</summary>
    None,

    /// <summary>The price guide (eBay listings).</summary>
    Guide,

    /// <summary>The value typed on the item (it always wins).</summary>
    Manual,
}

/// <summary>What the price guide does with a listing.</summary>
public enum ListingState
{
    /// <summary>It counts for the price.</summary>
    Counted = 0,

    /// <summary>Left out: it isn't this product (another edition, a lot, a copy…).</summary>
    LeftOut = 1,

    /// <summary>Left out until someone says: it might be something else (Check asks about it).</summary>
    Unsure = 2,
}

/// <summary>What a person said about a listing.</summary>
public enum ListingVerdict
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>It's the same thing: count it.</summary>
    Mine = 1,

    /// <summary>It's something else: never count it.</summary>
    NotMine = 2,
}

/// <summary>How much a price can be trusted, by how many listings it comes from.</summary>
public enum PriceTrust
{
    /// <summary>No price.</summary>
    None,

    /// <summary>Three listings or fewer.</summary>
    Thin,

    /// <summary>Four to seven.</summary>
    Fair,

    /// <summary>Eight or more.</summary>
    Solid,
}
