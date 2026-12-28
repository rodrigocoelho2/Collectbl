using System.Globalization;
using System.Text;
using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Sdk.Models;
using Collectbl.Website.Model;

namespace Collectbl.Website.Helpers;

/// <summary>
/// A list pasted into Add → Import list: one thing a line, the columns split by "|".
/// <code>
/// type | name | platform | region | has | condition | paid | bought | variant | notes
/// game | Pokémon Red | gb | pal | cartridge | mint | 42 | 2026-10 |  |
/// console | Game Boy Color | gbc | pal | console | very good | 65 | 2026-03 | Atomic Purple | restored
/// </code>
/// Only the type, the name and the platform are needed; the rest can be left empty (PAL, the cartridge or console
/// alone, no condition). "wishlist game" or "wishlist console" puts it on the wishlist, with the paid column as the
/// alert price. Lines starting with # and empty lines are skipped.
/// </summary>
public static partial class ImportList
{
    /// <summary>What was recognised in a photo, as lines of the list.</summary>
    /// <param name="games">The things.</param>
    /// <returns>The text.</returns>
    public static string FromPhoto(IEnumerable<ShelfGameDTO> games) => string.Join('\n', games.Select(static g =>
    {
        var type = g.Kind switch { ItemKind.Console => "console", ItemKind.Accessory => "accessory", _ => "game" };
        var disc = Platforms.Get(g.PlatformKey).Media == "disc";
        var has = g.Kind != ItemKind.Game ? "console" + (g.HasBox ? " box" : string.Empty) : g.HasBox ? "complete" : disc ? "disc" : "cartridge";
        return $"{type} | {g.Title.Replace('|', ' ').Replace('\n', ' ')} | {g.PlatformKey ?? Platforms.OtherKey} | pal | {has}";
    }));

    /// <summary>Whether something on a line is already on the shelf: the same game of the catalog, or the same name, on the same platform.</summary>
    /// <param name="owned">What's on the shelf.</param>
    /// <param name="request">The line.</param>
    /// <param name="pick">The catalog's game picked for it.</param>
    /// <returns>True when it is.</returns>
    public static bool Has(IEnumerable<ItemDTO> owned, ItemSaveRequest request, CatalogGameDTO? pick) => owned.Any(i =>
        i.Kind == request.Kind
        && i.PlatformKey == request.PlatformKey
        && (i.Kind == ItemKind.Console
            ? string.Equals(i.Variant ?? string.Empty, request.Variant ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            : (pick is not null && i.IgdbId == pick.Id) || string.Equals(i.Name, pick?.Name ?? request.Name, StringComparison.OrdinalIgnoreCase)));

    /// <summary>The most lines one import takes.</summary>
    public const int MaxLines = 300;

    /// <summary>The columns, in order, for the help text.</summary>
    public const string Columns = "type | name | platform | region | has | condition | paid | bought | variant | notes";

    private static readonly Dictionary<string, string> PlatformAliases = new(StringComparer.Ordinal)
    {
        ["dsi"] = "ds", ["dsi xl"] = "ds", ["ds lite"] = "ds", ["nds"] = "ds",
        ["2ds"] = "3ds", ["2ds xl"] = "3ds", ["new 2ds xl"] = "3ds", ["3ds xl"] = "3ds", ["new 3ds"] = "3ds", ["new 3ds xl"] = "3ds",
        ["gba sp"] = "gba", ["game boy advance sp"] = "gba", ["gameboy advance sp"] = "gba", ["gb advance"] = "gba",
        ["gameboy"] = "gb", ["game boy pocket"] = "gb", ["gameboy color"] = "gbc", ["gb color"] = "gbc",
        ["psp 1000"] = "psp", ["psp 2000"] = "psp", ["psp 3000"] = "psp", ["psp go"] = "psp",
        ["vita"] = "vita", ["psvita"] = "vita", ["ps vita"] = "vita",
        ["playstation"] = "ps1", ["ps one"] = "ps1", ["switch lite"] = "switch", ["switch oled"] = "switch",
        ["n64"] = "n64", ["nintendo 64"] = "n64", ["gamecube"] = "gc", ["game cube"] = "gc",
    };

    /// <summary>
    /// Reads a pasted list.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>A line for each thing, with what was wrong with it.</returns>
    public static List<ImportLine> Parse(string? text)
    {
        var lines = new List<ImportLine>();
        var number = 0;
        foreach (var raw in (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            number++;
            var trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (lines.Count == MaxLines)
            {
                lines.Add(new ImportLine { Number = number, Text = trimmed, Errors = { $"Only {MaxLines} lines at a time: import the rest after." } });
                break;
            }

            lines.Add(ParseLine(number, trimmed));
        }

        return lines;
    }

    /// <summary>
    /// Reads one line.
    /// </summary>
    /// <param name="number">Its number in the text.</param>
    /// <param name="text">The line.</param>
    /// <returns>The thing, with what was wrong with it.</returns>
    public static ImportLine ParseLine(int number, string text)
    {
        var line = new ImportLine { Number = number, Text = text };
        var cells = text.Split('|').Select(static c => c.Trim()).ToArray();
        string Cell(int i) => i < cells.Length ? cells[i] : string.Empty;

        var request = line.Request;
        var type = Fold(Cell(0));
        if (type.StartsWith("wishlist ", StringComparison.Ordinal) || type.StartsWith("wish ", StringComparison.Ordinal))
        {
            request.Status = ItemStatus.Wishlist;
            type = type[(type.IndexOf(' ', StringComparison.Ordinal) + 1)..].Trim();
        }

        request.Kind = type switch
        {
            "game" or "jogo" => ItemKind.Game,
            "console" or "consola" or "handheld" => ItemKind.Console,
            "accessory" or "acessorio" or "controller" => ItemKind.Accessory,
            "other" or "outro" => ItemKind.Other,
            _ => 0,
        };
        if (request.Kind == 0)
        {
            request.Kind = ItemKind.Game;
            line.Errors.Add($"\"{Cell(0)}\" isn't a type: game, console, accessory or other.");
        }

        request.Name = Cell(1);
        if (request.Name.Length == 0)
        {
            line.Errors.Add("No name.");
        }

        if (FindPlatform(Cell(2)) is { } platform)
        {
            request.PlatformKey = platform;
        }
        else
        {
            request.PlatformKey = Platforms.OtherKey;
            line.Errors.Add(Cell(2).Length == 0 ? "No platform." : $"\"{Cell(2)}\" isn't a platform Collectbl knows.");
        }

        switch (Fold(Cell(3)))
        {
            case "" or "pal" or "eu" or "eur" or "europe" or "pt" or "uk":
                request.Region = Region.Pal;
                break;
            case "ntsc u" or "ntscu" or "ntsc" or "us" or "usa" or "na":
                request.Region = Region.NtscU;
                break;
            case "ntsc j" or "ntscj" or "jp" or "jap" or "japan" or "japao" or "japanese" or "japonesa":
                request.Region = Region.NtscJ;
                break;
            case "other" or "outra":
                request.Region = Region.Other;
                break;
            default:
                line.Errors.Add($"\"{Cell(3)}\" isn't a region: PAL, NTSC-U, NTSC-J or other.");
                break;
        }

        ReadParts(Cell(4), request, line.Errors);

        if (Cell(5).Length > 0)
        {
            request.Condition = Fold(Cell(5)) switch
            {
                "mint" or "new" or "like new" or "novo" => ItemCondition.Mint,
                "very good" or "vg" or "muito bom" => ItemCondition.VeryGood,
                "good" or "bom" => ItemCondition.Good,
                "fair" or "worn" or "razoavel" => ItemCondition.Fair,
                "poor" or "parts" or "for parts" or "mau" => ItemCondition.Poor,
                _ => null,
            };
            if (request.Condition is null)
            {
                line.Errors.Add($"\"{Cell(5)}\" isn't a condition: mint, very good, good, fair or poor.");
            }
        }

        if (Cell(6).Length > 0)
        {
            var price = ItemForm.ReadPrice(Cell(6));
            if (price is null or < 0)
            {
                line.Errors.Add($"\"{Cell(6)}\" isn't a price.");
            }
            else if (request.Status == ItemStatus.Wishlist)
            {
                request.TargetPrice = price;
            }
            else
            {
                request.PaidPrice = price;
            }
        }

        if (Cell(7).Length > 0)
        {
            request.PaidOn = ReadDay(Cell(7));
            if (request.PaidOn is null)
            {
                line.Errors.Add($"\"{Cell(7)}\" isn't a date: 2026-10, 2026-10-12 or 2026.");
            }
        }

        request.Variant = Cell(8).Length > 0 ? Cell(8) : null;
        request.Notes = Cell(9).Length > 0 ? string.Join(" | ", cells.Skip(9).Where(static c => c.Length > 0)) : null;

        // A console's name defaults to its platform's.
        if (request.Kind == ItemKind.Console && request.Name.Length == 0 && request.PlatformKey != Platforms.OtherKey)
        {
            request.Name = Platforms.Get(request.PlatformKey).Name;
            line.Errors.Remove("No name.");
        }

        return line;
    }

    /// <summary>
    /// The platform a cell names: its key, its name, its short name, a model ("DSi XL", "2DS XL", "PSP 3000") or how
    /// listings name it.
    /// </summary>
    /// <param name="text">The cell.</param>
    /// <returns>The platform's key, or null.</returns>
    public static string? FindPlatform(string? text)
    {
        var folded = Fold(text);
        if (folded.Length == 0)
        {
            return null;
        }

        if (PlatformAliases.TryGetValue(folded, out var alias))
        {
            return alias;
        }

        var compact = folded.Replace(" ", string.Empty, StringComparison.Ordinal);
        foreach (var platform in Platforms.All)
        {
            if (platform.Key == Platforms.OtherKey)
            {
                continue;
            }

            if (compact == platform.Key.ToLowerInvariant()
                || folded == Fold(platform.Name) || folded == Fold(platform.Short) || folded == Fold(platform.Search)
                || platform.Words.Any(w => Fold(w) == folded))
            {
                return platform.Key;
            }
        }

        return null;
    }

    /// <summary>
    /// How well a catalog game's name matches the name typed: 100 the same, less for every word more or missing,
    /// 0 when a word typed isn't there. "Version" and "edition" don't count.
    /// </summary>
    /// <param name="typed">The name typed.</param>
    /// <param name="candidate">The catalog's name.</param>
    /// <returns>0–100.</returns>
    public static int Score(string typed, string candidate)
    {
        var want = Words(typed);
        var have = Words(candidate);
        if (want.Count == 0 || have.Count == 0)
        {
            return 0;
        }

        if (want.SequenceEqual(have))
        {
            return 100;
        }

        if (!want.All(have.Contains))
        {
            return 0;
        }

        return Math.Max(10, 90 - (10 * (have.Count - want.Count)));
    }

    /// <summary>
    /// The candidate to pick by default: the best score, the catalog's order among equals.
    /// </summary>
    /// <param name="typed">The name typed.</param>
    /// <param name="candidates">The catalog's games, best match first.</param>
    /// <returns>Its index, or -1 when none matches the words typed.</returns>
    public static int BestMatch(string typed, IReadOnlyList<CatalogGameDTO> candidates) => Match(typed, candidates).Index;

    /// <summary>
    /// The candidate to pick by default, and whether it's sure: the best score against the name as typed or without
    /// its edition ("Metroid Prime 4: Beyond - Nintendo Switch 2 Edition" is "Metroid Prime 4: Beyond"), the
    /// catalog's order among equals. 70 or more is sure.
    /// </summary>
    /// <param name="typed">The name typed.</param>
    /// <param name="candidates">The catalog's games, best match first.</param>
    /// <returns>Its index (-1 when none matches the words) and whether it's sure.</returns>
    public static (int Index, bool Sure) Match(string typed, IReadOnlyList<CatalogGameDTO> candidates)
    {
        var core = Core(typed);
        var best = -1;
        var bestScore = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            var score = Math.Max(Score(typed, candidates[i].Name), Score(core, candidates[i].Name));
            if (score > bestScore)
            {
                best = i;
                bestScore = score;
            }
        }

        return (best, bestScore >= 70);
    }

    /// <summary>
    /// Other words to search when the name as typed finds nothing: without what follows a dash ("Metroid Prime 4:
    /// Beyond - Nintendo Switch 2 Edition"), without an edition ("Overwatch: Origins Edition"), then only what comes
    /// before the colon ("Ratchet &amp; Clank: QForce", whose catalog name is another).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The other searches, best first; none the same as the name.</returns>
    public static List<string> SimplerQueries(string? name)
    {
        var core = Core(name);
        var tries = new List<string> { core };
        var colon = core.IndexOf(':', StringComparison.Ordinal);
        if (colon > 0)
        {
            tries.Add(core[..colon].Trim());
        }

        var original = Fold(name);
        return [.. tries.Where(t => t.Length > 1 && Fold(t) != original).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// A name without what follows a dash or a bracket, and without an edition: "Metroid Prime 4: Beyond - Nintendo
    /// Switch 2 Edition" is "Metroid Prime 4: Beyond", "Overwatch: Origins Edition" is "Overwatch".
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The name's core.</returns>
    public static string Core(string? name)
    {
        var text = (name ?? string.Empty).Trim();
        foreach (var dash in new[] { " - ", " – ", " — ", " (" })
        {
            var at = text.IndexOf(dash, StringComparison.Ordinal);
            if (at > 0)
            {
                text = text[..at].Trim();
            }
        }

        var core = EditionPattern().Replace(text, string.Empty).Trim();
        return core.Length > 1 ? core : text;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"[:\-–]?\s*(?:[\p{L}\p{N}'’.]+\s+){0,3}Edition\b.*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex EditionPattern();

    /// <summary>
    /// Lower case, without accents, with letters, digits and single spaces only.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The folded text.</returns>
    public static string Fold(string? text)
    {
        var decomposed = (text ?? string.Empty).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var space = false;
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c is '\'' or '’')
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                if (space && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(char.ToLowerInvariant(c));
                space = false;
            }
            else
            {
                space = true;
            }
        }

        return builder.ToString();
    }

    private static List<string> Words(string text) =>
        [.. Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(static w => w is not ("version" or "edition" or "the"))];

    private static void ReadParts(string cell, ItemSaveRequest request, List<string> errors)
    {
        request.HasItem = true;
        var words = Fold(cell);
        if (words.Length == 0)
        {
            return;
        }

        request.HasItem = false;
        var tokens = words.Split(' ');
        for (var i = 0; i < tokens.Length; i++)
        {
            var token = tokens[i];
            switch (token)
            {
                case "loose" or "cart" or "cartridge" or "cartucho" or "disc" or "disco" or "card" or "console" or "consola" or "game" or "jogo" or "item":
                    request.HasItem = true;
                    break;
                case "box" or "caixa" or "boxed":
                    request.HasItem = true;
                    request.HasBox = true;
                    break;
                case "manual":
                    request.HasManual = true;
                    break;
                case "extras" or "inserts" or "insert" or "poster" or "map":
                    request.HasExtras = true;
                    break;
                case "sealed" or "selado":
                    request.HasItem = request.HasBox = request.HasManual = request.IsSealed = true;
                    break;
                case "cib" or "complete" or "completo":
                    request.HasItem = request.HasBox = request.HasManual = true;
                    break;
                case "only" or "and" or "with" or "e" or "com" or "so" or "apenas":
                    break;
                case "no" or "sem" when i + 1 < tokens.Length:
                    i++;
                    if (tokens[i] is "box" or "caixa")
                    {
                        request.HasBox = false;
                    }
                    else if (tokens[i] == "manual")
                    {
                        request.HasManual = false;
                    }

                    break;
                default:
                    errors.Add($"\"{cell}\": say what's there with cartridge (or disc, console), box, manual, extras, sealed or complete.");
                    request.HasItem = true;
                    return;
            }
        }

        if (!request.HasItem && !request.HasBox && !request.HasManual && !request.HasExtras)
        {
            request.HasItem = true;
        }
    }

    private static DateOnly? ReadDay(string text)
    {
        string[] formats = ["yyyy-MM-dd", "yyyy-MM", "yyyy", "dd/MM/yyyy", "MM/yyyy"];
        return DateOnly.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
    }
}

/// <summary>A line of an imported list.</summary>
public sealed class ImportLine
{
    /// <summary>Gets or sets its number in the text.</summary>
    public int Number { get; set; }

    /// <summary>Gets or sets the line as typed.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets what will be saved (the user and the catalog's game are set later).</summary>
    public ItemSaveRequest Request { get; } = new() { Name = string.Empty };

    /// <summary>Gets what's wrong with it (empty: nothing).</summary>
    public List<string> Errors { get; } = [];

    /// <summary>Gets a value indicating whether it can be added.</summary>
    public bool IsValid => Errors.Count == 0;
}
