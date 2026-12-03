namespace Collectbl.Library.Platforms;

/// <summary>
/// The consoles and handhelds Collectbl knows, oldest family first. The key is what's stored with every item; the
/// IGDB id links a game's platforms to these; the words are how listings name the platform (eBay titles in Spanish,
/// German, French, Italian or English all use these), so the price guide can tell a Game Boy listing from a Game Boy
/// Color one. Adding a platform: a new line here (never change a key that's in use).
/// </summary>
public static class Platforms
{
    /// <summary>The key of "something else" (no platform on the list).</summary>
    public const string OtherKey = "other";

    /// <summary>Every platform, in the order the pickers show them.</summary>
    public static readonly IReadOnlyList<Platform> All =
    [
        // Nintendo, home
        new("nes", "Nintendo Entertainment System", "NES", "Nintendo", [18], 1986, "cartridge", false, "#C4423A", "NES", ["nes", "nintendo nes", "famicom"]),
        new("snes", "Super Nintendo", "SNES", "Nintendo", [19, 58], 1992, "cartridge", false, "#9C95B8", "Super Nintendo", ["snes", "super nintendo", "super nes", "super famicom", "sfc"]),
        new("n64", "Nintendo 64", "N64", "Nintendo", [4], 1997, "cartridge", false, "#2F9E58", "Nintendo 64", ["n64", "nintendo 64"]),
        new("gc", "GameCube", "GameCube", "Nintendo", [21], 2002, "disc", false, "#6E4FC9", "GameCube", ["gamecube", "game cube", "ngc"]),
        new("wii", "Wii", "Wii", "Nintendo", [5], 2006, "disc", false, "#9AA7B4", "Wii", ["wii", "nintendo wii"]),
        new("wiiu", "Wii U", "Wii U", "Nintendo", [41], 2012, "disc", false, "#2EA3D6", "Wii U", ["wii u", "wiiu"]),
        new("switch", "Nintendo Switch", "Switch", "Nintendo", [130], 2017, "card", false, "#E5484D", "Nintendo Switch", ["switch", "nintendo switch"]),
        new("switch2", "Nintendo Switch 2", "Switch 2", "Nintendo", [508], 2025, "card", false, "#FF6B5E", "Nintendo Switch 2", ["switch 2", "nintendo switch 2"]),

        // Nintendo, handheld
        new("gb", "Game Boy", "Game Boy", "Nintendo", [33], 1990, "cartridge", true, "#8FAF3A", "Game Boy", ["game boy", "gameboy", "gb", "dmg"]),
        new("gbc", "Game Boy Color", "GBC", "Nintendo", [22], 1998, "cartridge", true, "#A36BD6", "Game Boy Color", ["game boy color", "gameboy color", "game boy colour", "gbc"]),
        new("gba", "Game Boy Advance", "GBA", "Nintendo", [24], 2001, "cartridge", true, "#5B6CE0", "Game Boy Advance", ["game boy advance", "gameboy advance", "gba"]),
        new("ds", "Nintendo DS", "DS", "Nintendo", [20], 2005, "card", true, "#7C8A99", "Nintendo DS", ["nintendo ds", "nds", "ds", "ds lite"]),
        new("3ds", "Nintendo 3DS", "3DS", "Nintendo", [37, 137], 2011, "card", true, "#D94A6A", "Nintendo 3DS", ["3ds", "nintendo 3ds", "2ds", "new 3ds"]),

        // PlayStation
        new("ps1", "PlayStation", "PS1", "PlayStation", [7], 1995, "disc", false, "#7F96AE", "PlayStation 1", ["ps1", "psx", "psone", "ps one", "playstation 1", "playstation"]),
        new("ps2", "PlayStation 2", "PS2", "PlayStation", [8], 2000, "disc", false, "#3D5BD9", "PlayStation 2", ["ps2", "playstation 2"]),
        new("ps3", "PlayStation 3", "PS3", "PlayStation", [9], 2007, "disc", false, "#4C5A73", "PlayStation 3", ["ps3", "playstation 3"]),
        new("ps4", "PlayStation 4", "PS4", "PlayStation", [48], 2013, "disc", false, "#2C6BD8", "PlayStation 4", ["ps4", "playstation 4"]),
        new("ps5", "PlayStation 5", "PS5", "PlayStation", [167], 2020, "disc", false, "#B8C4D6", "PlayStation 5", ["ps5", "playstation 5"]),
        new("psp", "PlayStation Portable", "PSP", "PlayStation", [38], 2005, "disc", true, "#5E6B7E", "PSP", ["psp", "playstation portable"]),
        new("vita", "PlayStation Vita", "PS Vita", "PlayStation", [46], 2012, "card", true, "#3B78C2", "PS Vita", ["ps vita", "psvita", "playstation vita", "vita"]),

        // Xbox
        new("xbox", "Xbox", "Xbox", "Xbox", [11], 2002, "disc", false, "#5EA33D", "Xbox", ["xbox", "original xbox"]),
        new("x360", "Xbox 360", "Xbox 360", "Xbox", [12], 2005, "disc", false, "#7AB648", "Xbox 360", ["xbox 360", "x360"]),
        new("xone", "Xbox One", "Xbox One", "Xbox", [49], 2014, "disc", false, "#3E8E41", "Xbox One", ["xbox one"]),
        new("xsx", "Xbox Series X|S", "Xbox Series", "Xbox", [169], 2020, "disc", false, "#2D7A34", "Xbox Series X", ["xbox series x", "xbox series s", "xbox series"]),

        // Sega
        new("ms", "Master System", "Master System", "Sega", [64], 1987, "cartridge", false, "#C2453D", "Master System", ["master system", "sega master system", "sms"]),
        new("md", "Mega Drive", "Mega Drive", "Sega", [29], 1990, "cartridge", false, "#3F4A5C", "Mega Drive", ["mega drive", "megadrive", "genesis", "sega genesis"]),
        new("gg", "Game Gear", "Game Gear", "Sega", [35], 1991, "cartridge", true, "#4F5A66", "Game Gear", ["game gear", "gamegear"]),
        new("saturn", "Sega Saturn", "Saturn", "Sega", [32], 1995, "disc", false, "#5A5F8C", "Sega Saturn", ["saturn", "sega saturn"]),
        new("dc", "Dreamcast", "Dreamcast", "Sega", [23], 1999, "disc", false, "#E8853A", "Dreamcast", ["dreamcast"]),

        // Others
        new("a2600", "Atari 2600", "Atari 2600", "Atari", [59], 1977, "cartridge", false, "#B5703B", "Atari 2600", ["atari 2600", "atari vcs"]),
        new("pc", "PC (boxed)", "PC", "PC", [6], 1985, "disc", false, "#6B7280", "PC", ["pc", "pc cd rom", "windows"]),
        new(OtherKey, "Something else", "Other", "Other", [], 0, "other", false, "#8A8780", string.Empty, []),
    ];

    private static readonly Dictionary<string, Platform> ByKey = All.ToDictionary(static p => p.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>The families, in the order the pickers group them.</summary>
    public static IReadOnlyList<string> Families { get; } = [.. All.Select(static p => p.Family).Distinct()];

    /// <summary>Whether a key is on the list.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when it is.</returns>
    public static bool IsKnown(string? key) => key is not null && ByKey.ContainsKey(key);

    /// <summary>A platform by its key ("something else" for an unknown key).</summary>
    /// <param name="key">The key.</param>
    /// <returns>The platform.</returns>
    public static Platform Get(string? key) => key is not null && ByKey.TryGetValue(key, out var platform) ? platform : ByKey[OtherKey];

    /// <summary>The platform an IGDB platform id stands for.</summary>
    /// <param name="igdbId">IGDB's platform id.</param>
    /// <returns>The platform, or null when it isn't on the list (PC VR, mobile…).</returns>
    public static Platform? FromIgdb(int igdbId) => All.FirstOrDefault(p => p.IgdbIds.Contains(igdbId));
}

/// <summary>A console or handheld.</summary>
/// <param name="Key">What's stored ("gb", "ps2").</param>
/// <param name="Name">Its full name.</param>
/// <param name="Short">Its short name, for cards and chips.</param>
/// <param name="Family">Nintendo, PlayStation, Xbox, Sega, Atari, PC, Other.</param>
/// <param name="IgdbIds">IGDB's ids of the platform (some have a second one, e.g. the Super Famicom).</param>
/// <param name="Year">When it came out in Europe (0: none).</param>
/// <param name="Media">What its games come on: cartridge, disc or card.</param>
/// <param name="Handheld">Whether it's a handheld.</param>
/// <param name="Colour">Its colour on the shelf (the spine of the covers, the bars).</param>
/// <param name="Search">How a listing search names it ("Game Boy Color").</param>
/// <param name="Words">How listing titles name it, lower case, without accents.</param>
public sealed record Platform(
    string Key,
    string Name,
    string Short,
    string Family,
    IReadOnlyList<int> IgdbIds,
    int Year,
    string Media,
    bool Handheld,
    string Colour,
    string Search,
    IReadOnlyList<string> Words);
