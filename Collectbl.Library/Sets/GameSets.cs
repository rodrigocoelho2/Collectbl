using System.Globalization;
using System.Text;

namespace Collectbl.Library.Sets;

/// <summary>A game of a set.</summary>
/// <param name="PlatformKey">Its platform (a key of Collectbl.Library.Platforms).</param>
/// <param name="Name">Its name, as the catalog has it.</param>
/// <param name="Short">Its short name, for the tile.</param>
/// <param name="Also">Another name it was sold or catalogued under.</param>
public sealed record SetEntry(string PlatformKey, string Name, string Short, string? Also = null)
{
    /// <summary>Gets the entry's own key ("gb-pokemon-red-version"), kept in the database.</summary>
    public string Key { get; } = PlatformKey + "-" + string.Join('-', GameSets.Words(Name));
}

/// <summary>A set worth finishing: the games of one series on one console.</summary>
/// <param name="Key">Its key.</param>
/// <param name="Name">Its name.</param>
/// <param name="Entries">The games, in the order they came out.</param>
public sealed record GameSet(string Key, string Name, IReadOnlyList<SetEntry> Entries);

/// <summary>
/// The sets Collectbl knows (as they were sold in Europe). A set shows up once one of its games is on the shelf.
/// </summary>
public static class GameSets
{
    // Words that don't tell two games of a series apart.
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal) { "the", "of", "a", "an", "and", "to", "version", "edition", "special", "pal", "future" };

    private static readonly Dictionary<string, string> Numerals = new(StringComparer.Ordinal)
    {
        ["ii"] = "2", ["iii"] = "3", ["iv"] = "4", ["vi"] = "6", ["vii"] = "7", ["viii"] = "8", ["ix"] = "9", ["xii"] = "12",
    };

    /// <summary>Gets every set.</summary>
    public static IReadOnlyList<GameSet> All { get; } =
    [
        new("pokemon-gb", "Pokémon on Game Boy",
        [
            new("gb", "Pokémon Red Version", "Red"),
            new("gb", "Pokémon Blue Version", "Blue"),
            new("gb", "Pokémon Yellow Version", "Yellow"),
            new("gbc", "Pokémon Gold Version", "Gold"),
            new("gbc", "Pokémon Silver Version", "Silver"),
            new("gbc", "Pokémon Crystal Version", "Crystal"),
        ]),
        new("pokemon-gba", "Pokémon on Game Boy Advance",
        [
            new("gba", "Pokémon Ruby Version", "Ruby"),
            new("gba", "Pokémon Sapphire Version", "Sapphire"),
            new("gba", "Pokémon Emerald Version", "Emerald"),
            new("gba", "Pokémon FireRed Version", "FireRed"),
            new("gba", "Pokémon LeafGreen Version", "LeafGreen"),
        ]),
        new("pokemon-ds", "Pokémon on Nintendo DS",
        [
            new("ds", "Pokémon Diamond Version", "Diamond"),
            new("ds", "Pokémon Pearl Version", "Pearl"),
            new("ds", "Pokémon Platinum Version", "Platinum"),
            new("ds", "Pokémon HeartGold Version", "HeartGold"),
            new("ds", "Pokémon SoulSilver Version", "SoulSilver"),
            new("ds", "Pokémon Black Version", "Black"),
            new("ds", "Pokémon White Version", "White"),
            new("ds", "Pokémon Black Version 2", "Black 2"),
            new("ds", "Pokémon White Version 2", "White 2"),
        ]),
        new("pokemon-3ds", "Pokémon on Nintendo 3DS",
        [
            new("3ds", "Pokémon X", "X"),
            new("3ds", "Pokémon Y", "Y"),
            new("3ds", "Pokémon Omega Ruby", "Omega Ruby"),
            new("3ds", "Pokémon Alpha Sapphire", "Alpha Sapphire"),
            new("3ds", "Pokémon Sun", "Sun"),
            new("3ds", "Pokémon Moon", "Moon"),
            new("3ds", "Pokémon Ultra Sun", "Ultra Sun"),
            new("3ds", "Pokémon Ultra Moon", "Ultra Moon"),
        ]),
        new("pokemon-switch", "Pokémon on Switch",
        [
            new("switch", "Pokémon: Let's Go, Pikachu!", "Let's Go Pikachu"),
            new("switch", "Pokémon: Let's Go, Eevee!", "Let's Go Eevee"),
            new("switch", "Pokémon Sword", "Sword"),
            new("switch", "Pokémon Shield", "Shield"),
            new("switch", "Pokémon Brilliant Diamond", "Brilliant Diamond"),
            new("switch", "Pokémon Shining Pearl", "Shining Pearl"),
            new("switch", "Pokémon Legends: Arceus", "Arceus"),
            new("switch", "Pokémon Scarlet", "Scarlet"),
            new("switch", "Pokémon Violet", "Violet"),
            new("switch", "Pokémon Legends: Z-A", "Z-A"),
        ]),
        new("pokemon-n64", "Pokémon on Nintendo 64",
        [
            new("n64", "Pokémon Snap", "Snap"),
            new("n64", "Pokémon Stadium", "Stadium"),
            new("n64", "Pokémon Stadium 2", "Stadium 2"),
            new("n64", "Pokémon Puzzle League", "Puzzle League"),
        ]),
        new("pokemon-gc", "Pokémon on GameCube",
        [
            new("gc", "Pokémon Colosseum", "Colosseum"),
            new("gc", "Pokémon XD: Gale of Darkness", "XD"),
            new("gc", "Pokémon Channel", "Channel"),
        ]),
        new("zelda-gb", "Zelda on Game Boy",
        [
            new("gb", "The Legend of Zelda: Link's Awakening", "Link's Awakening"),
            new("gbc", "The Legend of Zelda: Link's Awakening DX", "Awakening DX"),
            new("gbc", "The Legend of Zelda: Oracle of Ages", "Oracle of Ages"),
            new("gbc", "The Legend of Zelda: Oracle of Seasons", "Oracle of Seasons"),
        ]),
        new("zelda-gba", "Zelda on Game Boy Advance",
        [
            new("gba", "The Legend of Zelda: A Link to the Past & Four Swords", "Link to the Past"),
            new("gba", "The Legend of Zelda: The Minish Cap", "Minish Cap"),
        ]),
        new("zelda-ds", "Zelda on DS and 3DS",
        [
            new("ds", "The Legend of Zelda: Phantom Hourglass", "Phantom Hourglass"),
            new("ds", "The Legend of Zelda: Spirit Tracks", "Spirit Tracks"),
            new("3ds", "The Legend of Zelda: Ocarina of Time 3D", "Ocarina 3D"),
            new("3ds", "The Legend of Zelda: A Link Between Worlds", "Between Worlds"),
            new("3ds", "The Legend of Zelda: Majora's Mask 3D", "Majora 3D"),
            new("3ds", "The Legend of Zelda: Tri Force Heroes", "Tri Force Heroes"),
        ]),
        new("zelda-n64", "Zelda on Nintendo 64",
        [
            new("n64", "The Legend of Zelda: Ocarina of Time", "Ocarina of Time"),
            new("n64", "The Legend of Zelda: Majora's Mask", "Majora's Mask"),
        ]),
        new("zelda-gc", "Zelda on GameCube and Wii",
        [
            new("gc", "The Legend of Zelda: The Wind Waker", "Wind Waker"),
            new("gc", "The Legend of Zelda: Four Swords Adventures", "Four Swords"),
            new("gc", "The Legend of Zelda: Twilight Princess", "Twilight Princess"),
            new("wii", "The Legend of Zelda: Twilight Princess", "Twilight Wii"),
            new("wii", "The Legend of Zelda: Skyward Sword", "Skyward Sword"),
        ]),
        new("zelda-switch", "Zelda on Switch",
        [
            new("switch", "The Legend of Zelda: Breath of the Wild", "Breath of the Wild"),
            new("switch", "The Legend of Zelda: Link's Awakening", "Link's Awakening"),
            new("switch", "The Legend of Zelda: Skyward Sword HD", "Skyward Sword HD"),
            new("switch", "The Legend of Zelda: Tears of the Kingdom", "Tears of the Kingdom"),
            new("switch", "The Legend of Zelda: Echoes of Wisdom", "Echoes of Wisdom"),
        ]),
        new("mario-gb", "Mario and Wario on Game Boy",
        [
            new("gb", "Super Mario Land", "Mario Land"),
            new("gb", "Super Mario Land 2: 6 Golden Coins", "Mario Land 2"),
            new("gb", "Wario Land: Super Mario Land 3", "Wario Land"),
            new("gb", "Wario Land II", "Wario Land II"),
            new("gbc", "Super Mario Bros. Deluxe", "Mario Deluxe"),
            new("gbc", "Wario Land 3", "Wario Land 3"),
        ]),
        new("mario-n64", "Mario on Nintendo 64",
        [
            new("n64", "Super Mario 64", "Mario 64"),
            new("n64", "Mario Kart 64", "Mario Kart 64"),
            new("n64", "Paper Mario", "Paper Mario"),
            new("n64", "Mario Party", "Mario Party"),
            new("n64", "Mario Party 2", "Mario Party 2"),
            new("n64", "Mario Party 3", "Mario Party 3"),
            new("n64", "Mario Tennis", "Mario Tennis"),
            new("n64", "Mario Golf", "Mario Golf"),
        ]),
        new("mario-gc", "Mario on GameCube",
        [
            new("gc", "Super Mario Sunshine", "Sunshine"),
            new("gc", "Luigi's Mansion", "Luigi's Mansion"),
            new("gc", "Mario Kart: Double Dash!!", "Double Dash"),
            new("gc", "Paper Mario: The Thousand-Year Door", "Thousand-Year Door"),
        ]),
        new("metroid-gc", "Metroid Prime",
        [
            new("gc", "Metroid Prime", "Prime"),
            new("gc", "Metroid Prime 2: Echoes", "Echoes"),
            new("wii", "Metroid Prime 3: Corruption", "Corruption"),
        ]),
        new("metroid-gba", "Metroid on Game Boy Advance",
        [
            new("gba", "Metroid Fusion", "Fusion"),
            new("gba", "Metroid: Zero Mission", "Zero Mission"),
        ]),
        new("dkc-snes", "Donkey Kong Country",
        [
            new("snes", "Donkey Kong Country", "Country"),
            new("snes", "Donkey Kong Country 2: Diddy's Kong Quest", "Country 2"),
            new("snes", "Donkey Kong Country 3: Dixie Kong's Double Trouble!", "Country 3"),
        ]),
        new("ff-ps1", "Final Fantasy on PlayStation",
        [
            new("ps1", "Final Fantasy VII", "VII"),
            new("ps1", "Final Fantasy VIII", "VIII"),
            new("ps1", "Final Fantasy IX", "IX"),
        ]),
        new("ff-ps2", "Final Fantasy on PlayStation 2",
        [
            new("ps2", "Final Fantasy X", "X"),
            new("ps2", "Final Fantasy X-2", "X-2"),
            new("ps2", "Final Fantasy XII", "XII"),
        ]),
        new("crash-ps1", "Crash Bandicoot on PlayStation",
        [
            new("ps1", "Crash Bandicoot", "Crash"),
            new("ps1", "Crash Bandicoot 2: Cortex Strikes Back", "Crash 2", "Crash Bandicoot: Cortex Strikes Back"),
            new("ps1", "Crash Bandicoot 3: Warped", "Crash 3", "Crash Bandicoot: Warped"),
            new("ps1", "Crash Team Racing", "Team Racing"),
            new("ps1", "Crash Bash", "Crash Bash"),
        ]),
        new("spyro-ps1", "Spyro on PlayStation",
        [
            new("ps1", "Spyro the Dragon", "The Dragon"),
            new("ps1", "Spyro 2: Gateway to Glimmer", "Gateway to Glimmer", "Spyro 2: Ripto's Rage!"),
            new("ps1", "Spyro: Year of the Dragon", "Year of the Dragon"),
        ]),
        new("re-ps1", "Resident Evil on PlayStation",
        [
            new("ps1", "Resident Evil", "Resident Evil"),
            new("ps1", "Resident Evil 2", "Resident Evil 2"),
            new("ps1", "Resident Evil 3: Nemesis", "Nemesis"),
        ]),
        new("gta-ps2", "GTA on PlayStation 2",
        [
            new("ps2", "Grand Theft Auto III", "III"),
            new("ps2", "Grand Theft Auto: Vice City", "Vice City"),
            new("ps2", "Grand Theft Auto: San Andreas", "San Andreas"),
        ]),
        new("mgs-ps2", "Metal Gear Solid on PlayStation 2",
        [
            new("ps2", "Metal Gear Solid 2: Sons of Liberty", "Sons of Liberty"),
            new("ps2", "Metal Gear Solid 3: Snake Eater", "Snake Eater"),
        ]),
        new("gow", "God of War",
        [
            new("ps2", "God of War", "God of War"),
            new("ps2", "God of War II", "II"),
            new("ps3", "God of War III", "III"),
            new("ps3", "God of War: Ascension", "Ascension"),
        ]),
        new("souls-ps4", "Souls on PlayStation 4",
        [
            new("ps4", "Bloodborne", "Bloodborne"),
            new("ps4", "Dark Souls III", "Dark Souls III"),
            new("ps4", "Dark Souls: Remastered", "Remastered"),
            new("ps4", "Sekiro: Shadows Die Twice", "Sekiro"),
            new("ps4", "Elden Ring", "Elden Ring"),
        ]),
        new("ratchet-ps3", "Ratchet & Clank on PlayStation 3",
        [
            new("ps3", "Ratchet & Clank Future: Tools of Destruction", "Tools of Destruction"),
            new("ps3", "Ratchet & Clank Future: A Crack in Time", "A Crack in Time"),
            new("ps3", "Ratchet & Clank: All 4 One", "All 4 One"),
            new("ps3", "Ratchet & Clank: Full Frontal Assault", "Full Frontal Assault", "Ratchet & Clank: QForce"),
            new("ps3", "Ratchet & Clank: Into the Nexus", "Into the Nexus", "Ratchet & Clank: Nexus"),
        ]),
    ];

    /// <summary>
    /// The game of a set that an owned game is: every word of the entry is in its name, and of the entries that fit
    /// the one with the most words wins ("Pokémon Black Version 2" is Black 2, not Black). A name with a number
    /// the entry doesn't have is another game ("Crash Bandicoot 4" isn't Crash Bandicoot).
    /// </summary>
    /// <param name="set">The set.</param>
    /// <param name="platformKey">The owned game's platform.</param>
    /// <param name="name">The owned game's name.</param>
    /// <returns>The entry, or null.</returns>
    public static SetEntry? Match(GameSet set, string platformKey, string? name)
    {
        var words = Words(name).ToHashSet(StringComparer.Ordinal);
        return set.Entries
            .Where(e => e.PlatformKey == platformKey)
            .SelectMany(static e => new[] { e.Name, e.Also }.OfType<string>().Select(name => (Entry: e, Words: Words(name).Where(static w => !Filler.Contains(w)).ToList())))
            .Where(e => e.Words.All(words.Contains) && !words.Any(w => IsNumber(w) && !e.Words.Contains(w)))
            .OrderByDescending(static e => e.Words.Count)
            .Select(static e => e.Entry)
            .FirstOrDefault();
    }

    /// <summary>A name's words: lower case, no accents, no punctuation.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The words.</returns>
    internal static List<string> Words(string? name)
    {
        var text = new StringBuilder();
        foreach (var ch in (name ?? string.Empty).Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark || ch is '\'' or '’')
            {
                continue;
            }

            text.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }

        return [.. text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(static w => Numerals.GetValueOrDefault(w, w))];
    }

    private static bool IsNumber(string word) => word.All(char.IsAsciiDigit);
}
