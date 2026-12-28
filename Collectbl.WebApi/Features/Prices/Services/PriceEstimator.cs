using Collectbl.Library.Enums;
using Collectbl.Library.Platforms;
using Collectbl.Library.Prices;

namespace Collectbl.WebApi.Features.Prices.Services;

/// <summary>A listing as the price guide reads it.</summary>
/// <param name="Id">eBay's item id (the same listing seen on two sites counts once).</param>
/// <param name="Title">The title.</param>
/// <param name="Price">The asking price, in <paramref name="Currency"/>.</param>
/// <param name="Currency">The currency (only euros count).</param>
/// <param name="ConditionId">eBay's condition id (1000 new, 3000 used…), when given.</param>
/// <param name="Url">The listing's page.</param>
/// <param name="Site">The eBay site it was found on.</param>
internal sealed record Listing(string Id, string Title, decimal Price, string Currency, int? ConditionId, string? Url, string Site = "");

/// <summary>A listing and what the guide did with it.</summary>
/// <param name="Listing">The listing.</param>
/// <param name="Tier">The price it is about (null: none).</param>
/// <param name="State">Counted, left out, or not sure.</param>
/// <param name="Reason">Why it doesn't count, in plain words.</param>
internal sealed record JudgedListing(Listing Listing, PriceTier? Tier, ListingState State, string? Reason);

/// <summary>What is already known about a product's listings: what people said, when each was first seen, what went.</summary>
/// <param name="Verdicts">What was said, by listing id.</param>
/// <param name="TitleVerdicts">What was said, by normalized title (the same thing listed again).</param>
/// <param name="FirstSeen">When each listing was first seen.</param>
/// <param name="Sold">The listings that counted and went in the last 90 days: probably sold.</param>
/// <param name="Now">Now.</param>
internal sealed record ListingMemory(
    IReadOnlyDictionary<string, ListingVerdict> Verdicts,
    IReadOnlyDictionary<string, ListingVerdict> TitleVerdicts,
    IReadOnlyDictionary<string, DateTime> FirstSeen,
    IReadOnlyList<(PriceTier Tier, decimal Price)> Sold,
    DateTime Now)
{
    /// <summary>Nothing known yet.</summary>
    public static readonly ListingMemory Empty = new(
        new Dictionary<string, ListingVerdict>(), new Dictionary<string, ListingVerdict>(), new Dictionary<string, DateTime>(), [], DateTime.MinValue);
}

/// <summary>What is being priced.</summary>
/// <param name="Kind">Game, console, accessory or other.</param>
/// <param name="PlatformKey">The platform.</param>
/// <param name="Region">The region.</param>
/// <param name="Name">The name.</param>
/// <param name="Variant">The edition or colour (consoles), when there is one.</param>
/// <param name="Query">The words that were searched.</param>
/// <param name="CustomQuery">Whether the words were typed by someone (then titles are matched against them, not the name).</param>
internal sealed record PricedProduct(ItemKind Kind, string PlatformKey, Region Region, string Name, string? Variant, string Query, bool CustomQuery = false);

/// <summary>A listing the guide used, and which price it counted for.</summary>
/// <param name="Title">The title.</param>
/// <param name="Price">The price.</param>
/// <param name="Tier">Loose, complete or sealed.</param>
/// <param name="Url">The listing's page.</param>
internal sealed record UsedListing(string Title, decimal Price, PriceTier Tier, string? Url);

/// <summary>The guide's three prices (medians) and how many listings each comes from.</summary>
internal sealed class PriceEstimate
{
    /// <summary>Gets or sets the loose price.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets how many listings the loose price comes from.</summary>
    public int LooseCount { get; set; }

    /// <summary>Gets or sets the complete-in-box price.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets how many listings the complete price comes from.</summary>
    public int CompleteCount { get; set; }

    /// <summary>Gets or sets the new / sealed price.</summary>
    public decimal? Sealed { get; set; }

    /// <summary>Gets or sets how many listings the sealed price comes from.</summary>
    public int SealedCount { get; set; }

    /// <summary>Gets or sets the listings counted (after the outliers went).</summary>
    public List<UsedListing> Used { get; set; } = [];

    /// <summary>Gets or sets every listing found, with what was done with it.</summary>
    public List<JudgedListing> Judged { get; set; } = [];

    /// <summary>Gets a value indicating whether any price was found.</summary>
    public bool HasAny => Loose is not null || Complete is not null || Sealed is not null;
}

/// <summary>
/// Turns the listings found on eBay into the price guide: it keeps the listings that are the product (the right name,
/// platform and region; no reproductions, lots, empty boxes or broken ones), sorts each into loose, complete in box or
/// sealed by what its title says, drops the outliers and takes the median of each. Asking prices, not sales: the
/// guide says so wherever it shows them.
/// </summary>
internal static class PriceEstimator
{
    /// <summary>The fewest listings a price is given from.</summary>
    public const int MinListings = 2;

    /// <summary>The most listings kept to show on the item page.</summary>
    public const int MaxShown = 30;

    // eBay's condition "New": never opened.
    private const int NewCondition = 1000;

    /// <summary>A listing that went weighs this much, against <see cref="AskingWeight"/> for one still for sale.</summary>
    internal const int SoldWeight = 6;

    /// <summary>The weight of a listing for sale.</summary>
    internal const int AskingWeight = 2;

    /// <summary>The weight of a listing nobody has bought in <see cref="StaleDays"/> days: its price is probably too high.</summary>
    internal const int StaleWeight = 1;

    /// <summary>After how many days a listing still for sale weighs less.</summary>
    internal const int StaleDays = 60;

    // Words that rule a listing out, and what to say about it.
    private static readonly (string Reason, string[] Words)[] Never =
    [
        ("A copy, not an original",
        [
            "repro", "reproduction", "reproduccion", "replica", "custom", "fan made", "homebrew", "fake", "bootleg",
        ]),
        ("Several things sold together",
        [
            "lote", "lot", "job lot", "bundle", "konvolut", "paquete", "pack de", "sammlung", "coleccion de", "collection of",
        ]),
        ("Broken, or for parts",
        [
            "for parts", "para piezas", "repuesto", "ricambi", "defekt", "defect", "defectuoso", "averiado", "no funciona",
            "not working", "broken", "roto", "kaputt", "hs", "faulty",
        ]),
        ("Only the box, the manual or a case",
        [
            "solo caja", "caja vacia", "only box", "box only", "empty box", "leerverpackung", "nur ovp", "boite seule",
            "boite vide", "solo scatola", "scatola vuota", "solo manual", "manual only", "only manual", "nur anleitung",
            "notice seule", "solo manuale", "solo instrucciones", "instructions only", "solo funda", "case only",
            "funda", "carcasa", "housing",
        ]),
        ("Something about it, not the thing itself",
        [
            "sticker", "pegatina", "aufkleber", "label only", "poster",
            "strategy guide", "guia oficial", "spieleberater", "llavero", "keychain", "figura", "figure", "amiibo", "physical case", "preorder", "preordine", "vorbestellung",
            "codigo", "download code", "dlc", "pre order", "reserva", "precommande",
        ]),
    ];

    // What may follow a "+" in a title without making it more than one copy.
    private static readonly string[] PlusParts =
    [
        "manual", "box", "caja", "booklet", "instrucciones", "anleitung", "notice", "case", "map", "mapa", "poster", "inserts", "ovp", "boite", "scatola", "libretto", "pal", "cib",
    ];

    private static readonly string[] SealedWords =
    [
        "sealed", "factory sealed", "precintado", "precintada", "sellado", "sellada", "versiegelt", "neu ovp versiegelt",
        "scelle", "sous blister", "blister", "sigillato", "selado", "nuevo precintado", "brand new sealed", "nib", "nuovo sigillato",
    ];

    private static readonly string[] CompleteWords =
    [
        "cib", "complete", "completo", "completa", "komplett", "vollstandig", "complet", "complete in box",
        "boxed complete", "completo in scatola", "completo con caja",
    ];

    private static readonly string[] IncompleteWords =
    [
        "incomplete", "incompleto", "incompleta", "not complete", "no completo", "unvollstandig", "incomplet",
        "sin manual", "no manual", "without manual", "ohne anleitung", "sans notice", "senza manuale", "missing manual",
    ];

    private static readonly string[] BoxWords =
    [
        "box", "boxed", "caja", "en caja", "con caja", "ovp", "boite", "en boite", "scatola", "in scatola", "estuche",
        "caixa", "big box",
    ];

    private static readonly string[] ManualWords =
    [
        "manual", "instrucciones", "anleitung", "notice", "manuale", "libretto", "booklet", "instructions",
    ];

    private static readonly string[] LooseWords =
    [
        "loose", "solo cartucho", "solo el cartucho", "cartucho suelto", "solo juego", "solo el juego", "sin caja",
        "nur modul", "nur das modul", "nur spiel", "nur das spiel", "nur cd", "modul", "ohne ovp", "cartouche seule",
        "jeu seul", "sans boite", "loose cart", "cart only", "cartridge only", "game only", "disc only", "disk only",
        "solo disco", "solo cd", "senza scatola", "solo cartuccia", "cartuccia sola", "unboxed", "sem caixa",
        "solo consola", "console only", "nur konsole", "console seule", "solo console",
    ];

    private static readonly string[] BundleWords =
    [
        "con juego", "con juegos", "mit spiel", "mit spielen", "avec jeu", "avec jeux", "con gioco", "con giochi",
        "with game", "with games", "games included", "juegos incluidos", "spiele",
    ];

    private static readonly string[] ConsoleWords = ["consola", "console", "konsole"];

    // Editions that are another product, priced apart: a listing naming one counts only when the item names it too.
    private static readonly string[] EditionWords =
    [
        "collector", "collectors", "coleccionista", "coleccion edicion", "sammler", "sammleredition", "collector s",
        "limited", "limitada", "limitee", "limitata", "steelbook", "deluxe", "premium edition", "edicion premium",
        "ultimate edition", "edicion ultimate", "special edition", "edicion especial", "launch edition", "day one",
        "art book", "artbook", "figure edition",
    ];

    // Consoles of a game or a birthday ("Switch 2 The Legend of Zelda", "40 Aniversario"), or sold with that game: another
    // product, unless the item names it too.
    private static readonly string[] ConsoleThemes =
    [
        "zelda", "mario", "pokemon", "pikachu", "eevee", "animal crossing", "splatoon", "fortnite", "kirby", "metroid", "donkey kong",
        "monster hunter", "minecraft", "call of duty", "fifa", "fc 26", "fc 27", "god of war", "spider man", "spiderman", "final fantasy",
        "gta", "grand theft auto", "astro bot", "hogwarts", "the last of us", "cyberpunk", "halo", "forza", "gears of war",
        "aniversario", "anniversary", "anniversaire", "jubilaum", "aniversari",
    ];

    // Console models: a listing naming one counts only when the item's name or variant names it too.
    private static readonly string[] ModelWords = ["pro", "digital", "oled", "lite", "xl", "ll", "mini", "sp", "micro", "slim"];

    // Consoles sold with games or extras: "PS5 + 2 juegos", "Switch 2 pack Mario Kart".
    private static readonly string[] ConsolePackWords =
    [
        "pack", "juego", "juegos", "juego incluido", "mario kart", "games", "spielen", "jeux", "giochi", "2 mandos",
        "dos mandos", "2 controllers", "two controllers",
    ];

    private static readonly string[] AccessoryWords =
    [
        "mando", "controller", "control pad", "gamepad", "joystick", "cable", "cargador", "charger", "netzteil",
        "joy con", "joycon", "joycons", "joy cons", "dualsense", "dualshock", "adaptador", "adapter", "memory card", "tarjeta de memoria", "speicherkarte", "funda", "bolsa", "tasche",
    ];

    private static readonly string[] PalWords = ["pal", "pal esp", "pal es", "pal ukv", "pal ita", "pal fr", "pal de", "eur", "europe", "europa", "esp", "espanol", "spanish", "ukv", "fah", "noe", "ita", "fra"];

    private static readonly string[] NtscUWords = ["ntsc", "ntsc u", "ntsc us", "usa", "us version", "american", "americana", "ntscu"];

    private static readonly string[] NtscJWords = ["ntsc j", "ntscj", "jap", "japan", "japanese", "japones", "japonesa", "jp", "japon", "jpn", "jpn version"];

    private static readonly HashSet<string> SequelNumbers = new(StringComparer.Ordinal)
    {
        "2", "3", "4", "5", "6", "7", "8", "9", "ii", "iii", "iv", "v", "vi", "vii", "viii", "ix",
    };

    /// <summary>
    /// The price guide of a product from the listings found.
    /// </summary>
    /// <param name="product">What is being priced.</param>
    /// <param name="listings">The listings, from every site searched.</param>
    /// <param name="currency">The currency prices are kept in.</param>
    /// <param name="memory">What is known about them already.</param>
    /// <returns>The estimate (no prices when too few listings matched).</returns>
    public static PriceEstimate Estimate(PricedProduct product, IEnumerable<Listing> listings, string currency = "EUR", ListingMemory? memory = null)
    {
        var known = memory ?? ListingMemory.Empty;
        var judged = Judge(product, listings, currency, known);
        var estimate = new PriceEstimate { Judged = judged };
        var used = new List<UsedListing>();
        foreach (var tier in new[] { PriceTier.Loose, PriceTier.Complete, PriceTier.Sealed })
        {
            var counted = judged.Where(j => j.State == ListingState.Counted && j.Tier == tier).Select(static j => j.Listing).ToList();
            var sold = known.Sold.Where(s => s.Tier == tier).Select(static s => s.Price).ToList();
            if (counted.Count + sold.Count < MinListings)
            {
                continue;
            }

            var median = PriceMath.Median(counted.Select(l => (l.Price, Weight(l, known))).Concat(sold.Select(static price => (price, SoldWeight))));
            var count = counted.Count + sold.Count;
            switch (tier)
            {
                case PriceTier.Loose:
                    (estimate.Loose, estimate.LooseCount) = (median, count);
                    break;
                case PriceTier.Complete:
                    (estimate.Complete, estimate.CompleteCount) = (median, count);
                    break;
                default:
                    (estimate.Sealed, estimate.SealedCount) = (median, count);
                    break;
            }

            used.AddRange(counted.Select(l => new UsedListing(l.Title.Trim(), l.Price, tier, l.Url)));
        }

        estimate.Used = [.. used.OrderBy(static u => u.Tier).ThenBy(static u => u.Price).Take(MaxShown)];
        return estimate;
    }

    /// <summary>
    /// Goes through the listings one by one: which count, for which price, and why the others don't. What a person
    /// said about a listing (or about the same title listed again) always wins.
    /// </summary>
    /// <param name="product">What is being priced.</param>
    /// <param name="listings">The listings.</param>
    /// <param name="currency">The currency prices are kept in.</param>
    /// <param name="known">What is known about them already.</param>
    /// <returns>Every listing in that currency, judged.</returns>
    internal static List<JudgedListing> Judge(PricedProduct product, IEnumerable<Listing> listings, string currency, ListingMemory known)
    {
        var media = Platforms.Get(product.PlatformKey).Media;
        var judged = new List<JudgedListing>();
        var candidates = new List<(Listing Listing, string Text)>();
        foreach (var listing in listings
            .Where(l => string.Equals(l.Currency, currency, StringComparison.OrdinalIgnoreCase) && l.Price > 0)
            .GroupBy(static l => l.Id)
            .Select(static g => g.First()))
        {
            var text = ListingText.Normalize(listing.Title);
            var verdict = known.Verdicts.GetValueOrDefault(listing.Id, known.TitleVerdicts.GetValueOrDefault(text));
            if (verdict == ListingVerdict.NotMine)
            {
                judged.Add(new JudgedListing(listing, TierOf(product.Kind, media, text, listing.ConditionId), ListingState.LeftOut, "You said it isn't yours"));
            }
            else if (verdict == ListingVerdict.Mine)
            {
                var tier = TierOf(product.Kind, media, text, listing.ConditionId) ?? (media == "cartridge" ? PriceTier.Loose : PriceTier.Complete);
                judged.Add(new JudgedListing(listing, tier, ListingState.Counted, null));
            }
            else if (WhyNot(product, text) is { } reason)
            {
                judged.Add(new JudgedListing(listing, null, ListingState.LeftOut, reason));
            }
            else
            {
                candidates.Add((listing, text));
            }
        }

        // Of the listings that fit, keep the ones that name the product best: "zelda ocarina time" beats "zelda majoras
        // mask" for Ocarina of Time on the N64, while "pokemon yellow" and "pokemon yellow special pikachu edition" are
        // both Pokémon Yellow.
        var keywords = Keywords(product);
        var floor = 0d;
        if (keywords.Count > 0 && candidates.Count > 0)
        {
            floor = Math.Max(0.5, candidates.Max(c => Score(keywords, c.Text)) - 0.34) - 1e-9;
        }

        var sorted = new List<(Listing Listing, PriceTier Tier)>();
        foreach (var (listing, text) in candidates)
        {
            var tier = TierOf(product.Kind, media, text, listing.ConditionId);
            if (keywords.Count > 0 && Score(keywords, text) < floor)
            {
                judged.Add(new JudgedListing(listing, null, ListingState.LeftOut, "Another game"));
            }
            else if (tier is not { } copy)
            {
                judged.Add(new JudgedListing(listing, null, ListingState.LeftOut, listing.ConditionId == NewCondition ? "Sold as new: often a copy" : "Box or manual missing: neither loose nor complete"));
            }
            else if (product.Kind != ItemKind.Accessory && ComesWithMore(listing.Title))
            {
                judged.Add(new JudgedListing(listing, copy, ListingState.Unsure, "It may come with something else"));
            }
            else
            {
                sorted.Add((listing, copy));
            }
        }

        // The odd prices: a little out and Check asks, far out and it goes.
        foreach (var group in sorted.GroupBy(static s => s.Tier))
        {
            var all = group.Select(static s => s.Listing).ToList();
            var kept = WithoutOutliers(all).Select(static l => l.Id).ToHashSet(StringComparer.Ordinal);
            var middle = PriceMath.Median(all.Select(static l => l.Price));
            foreach (var listing in all)
            {
                if (kept.Contains(listing.Id))
                {
                    judged.Add(new JudgedListing(listing, group.Key, ListingState.Counted, null));
                    continue;
                }

                var far = listing.Price > middle * 4m || listing.Price < middle / 4m;
                judged.Add(new JudgedListing(
                    listing,
                    group.Key,
                    far ? ListingState.LeftOut : ListingState.Unsure,
                    listing.Price > middle ? "Much dearer than the others" : "Much cheaper than the others"));
            }
        }

        return judged;
    }

    /// <summary>
    /// Whether a title sells the thing with something else after a "+" ("PS5 + 2 juegos"); the box or the manual don't count.
    /// </summary>
    /// <param name="title">The title, as written.</param>
    /// <returns>True when it may.</returns>
    internal static bool ComesWithMore(string title)
    {
        var parts = title.Split('+');
        return parts.Length > 1 && parts.Skip(1)
            .Select(static part => ListingText.Normalize(part).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault())
            .Any(static word => word is not null && (word.Length > 1 || char.IsAsciiDigit(word[0])) && !PlusParts.Contains(word));
    }

    private static int Weight(Listing listing, ListingMemory known) =>
        known.FirstSeen.TryGetValue(listing.Id, out var first) && known.Now - first > TimeSpan.FromDays(StaleDays) ? StaleWeight : AskingWeight;

    /// <summary>
    /// Whether a title can be the product at all: none of the words that rule a listing out, the right platform (or
    /// none named), the right region, not a sequel the name doesn't have, and the right kind of thing (a game alone,
    /// a console alone).
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="text">The normalized title.</param>
    /// <returns>True when it can be.</returns>
    internal static bool Fits(PricedProduct product, string text) => WhyNot(product, text) is null;

    /// <summary>
    /// Why a title can't be the product, in plain words.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="text">The normalized title.</param>
    /// <returns>The reason, or null when it can be.</returns>
    internal static string? WhyNot(PricedProduct product, string text)
    {
        if (text.Length == 0)
        {
            return "No title";
        }

        foreach (var (reason, words) in Never)
        {
            if (ListingText.HasAny(text, words))
            {
                return reason;
            }
        }

        var named = ListingText.PlatformsIn(text);
        if (named.Count > 0 && !named.Contains(product.PlatformKey) && product.PlatformKey != Platforms.OtherKey)
        {
            return "For another console";
        }

        if (named.Count > 1 && product.Kind == ItemKind.Game)
        {
            return "For more than one console";   // "for PS4 and PS5", "GB GBC GBA lot": not one copy of one game
        }

        if (!RegionFits(product.Region, text))
        {
            return "From another region";
        }

        // What the item itself is called: its name, its variant and any words searched for it.
        var own = ListingText.Normalize(string.Join(' ', product.Name, product.Variant, product.CustomQuery ? product.Query : null));

        switch (product.Kind)
        {
            case ItemKind.Game:
                if (ListingText.HasAny(text, ConsoleWords))
                {
                    return "Comes with a console";   // a console with the game
                }

                if (HasSequelTheNameHasNot(product, text))
                {
                    return "Another game of the series";
                }

                if (EditionWords.Any(w => ListingText.HasAny(text, [w]) && !ListingText.HasAny(own, [w])))
                {
                    return "A collector's or special edition";   // a collector's or limited edition is another product
                }

                break;
            case ItemKind.Console:
                if (ListingText.HasAny(text, BundleWords) || ListingText.HasAny(text, ConsolePackWords))
                {
                    return "Comes with games or extras";
                }

                if (ConsoleThemes.Any(w => ListingText.HasAny(text, [w]) && !ListingText.HasAny(own, [w])))
                {
                    return "A special edition, or with a game";
                }

                if (ModelWords.Any(w => w != "slim" && ListingText.HasAny(text, [w]) && !ListingText.HasAny(own, [w])))
                {
                    return "Another model";   // a PS5 Pro or a Digital Edition for a plain PS5; an OLED for a Lite
                }

                if (ListingText.HasAny(text, AccessoryWords) && !ListingText.HasAny(text, ConsoleWords))
                {
                    return "An accessory, not the console";   // a controller or a charger for the console, not the console
                }

                break;
        }

        return null;
    }

    /// <summary>
    /// Which price a listing counts for, from its title (and eBay's "new" condition, for sealed): sealed words; complete
    /// words, or a box and a manual both named; loose words. A title that says nothing counts as loose for cartridges
    /// and consoles (that's how they're usually sold) and as complete for discs and cards (they come in their case).
    /// A box without the manual, or the other way round, isn't counted. Anything sold as new counts as sealed, so a new
    /// console doesn't raise the price of a used one; a cartridge "new" without its box is left out (often a copy).
    /// </summary>
    /// <param name="kind">What the product is.</param>
    /// <param name="media">The platform's media.</param>
    /// <param name="text">The normalized title.</param>
    /// <param name="conditionId">eBay's condition id.</param>
    /// <returns>The tier, or null when the listing doesn't count.</returns>
    internal static PriceTier? TierOf(ItemKind kind, string media, string text, int? conditionId)
    {
        if (ListingText.HasAny(text, SealedWords))
        {
            return PriceTier.Sealed;
        }

        var incomplete = ListingText.HasAny(text, IncompleteWords);
        var box = ListingText.HasAny(text, BoxWords);
        var manual = ListingText.HasAny(text, ManualWords);
        var loose = ListingText.HasAny(text, LooseWords);

        if (kind is ItemKind.Console or ItemKind.Accessory or ItemKind.Other)
        {
            if (loose)
            {
                return PriceTier.Loose;
            }

            if (conditionId == NewCondition && !incomplete)
            {
                return PriceTier.Sealed;
            }

            if (box || ListingText.HasAny(text, CompleteWords))
            {
                return PriceTier.Complete;
            }

            return PriceTier.Loose;
        }

        if (conditionId == NewCondition && !incomplete)
        {
            return media != "cartridge" || box || ListingText.HasAny(text, CompleteWords) ? PriceTier.Sealed : null;
        }

        if (!incomplete && (ListingText.HasAny(text, CompleteWords) || (box && manual)))
        {
            return PriceTier.Complete;
        }

        if (loose)
        {
            return PriceTier.Loose;
        }

        if (box || manual || incomplete)
        {
            return null;   // boxed without the manual (or only some of it): neither price
        }

        return media == "cartridge" ? PriceTier.Loose : PriceTier.Complete;
    }

    /// <summary>
    /// The median of some prices, to the cent.
    /// </summary>
    /// <param name="prices">The prices (at least one).</param>
    /// <returns>The median.</returns>
    internal static decimal Median(IReadOnlyList<decimal> prices) => PriceMath.Median(prices);

    /// <summary>
    /// The listings without the outliers: from four listings on, the ones beyond 1.5 × the spread between the first and
    /// third quarter (a €4 "for parts" that slipped through, a €900 dream price); and never anything under a third or
    /// over three times the median.
    /// </summary>
    /// <param name="listings">The listings of one tier.</param>
    /// <returns>The ones kept.</returns>
    internal static List<Listing> WithoutOutliers(List<Listing> listings)
    {
        if (listings.Count < 3)
        {
            return listings;
        }

        var prices = listings.Select(static l => l.Price).OrderBy(static p => p).ToList();
        var median = Median(prices);
        var kept = listings.Where(l => l.Price >= median / 3m && l.Price <= median * 3m).ToList();
        if (kept.Count < 4)
        {
            return kept;
        }

        var sorted = kept.Select(static l => l.Price).OrderBy(static p => p).ToList();
        var q1 = PriceMath.Quantile(sorted, 0.25m);
        var q3 = PriceMath.Quantile(sorted, 0.75m);
        var spread = q3 - q1;
        return [.. kept.Where(l => l.Price >= q1 - (1.5m * spread) && l.Price <= q3 + (1.5m * spread))];
    }

    /// <summary>
    /// The words a title should have to be the product: the words typed for the search when someone typed them (a
    /// Spanish "Pokemon Amarillo"), else the name's; for a console only its edition or colour. Platform words never count.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The words.</returns>
    internal static List<string> Keywords(PricedProduct product)
    {
        var text = product.CustomQuery
            ? product.Query
            : product.Kind == ItemKind.Console
                ? product.Variant
                : string.IsNullOrWhiteSpace(product.Variant) ? product.Name : product.Name + " " + product.Variant;
        var words = ListingText.Keywords(text);
        var kept = ListingText.Keywords(WithoutPlatformWords(ListingText.Normalize(text)));
        return kept.Count > 0 ? kept : words;
    }

    private static double Score(IReadOnlyList<string> keywords, string text) =>
        keywords.Count == 0 ? 1 : keywords.Count(k => ListingText.Has(text, k)) / (double)keywords.Count;

    private static bool RegionFits(Region region, string text)
    {
        var ntscU = ListingText.HasAny(text, NtscUWords) && !ListingText.HasAny(text, NtscJWords);
        var ntscJ = ListingText.HasAny(text, NtscJWords);
        return region switch
        {
            Region.Pal => !ntscU && !ntscJ,
            Region.NtscU => ntscU,
            Region.NtscJ => ntscJ,
            _ => true,
        } || (region == Region.Pal && ListingText.HasAny(text, PalWords) && !ntscJ && !ListingText.Has(text, "usa"));
    }

    // "super mario land 2" for Super Mario Land, "pokemon mystery dungeon 2"…: a sequel number in the title that the
    // name doesn't have (platform words like "playstation 2" taken out first).
    private static bool HasSequelTheNameHasNot(PricedProduct product, string text)
    {
        var name = ListingText.Normalize(product.Name + " " + product.Variant + " " + product.Query);
        return WithoutPlatformWords(text).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(word => SequelNumbers.Contains(word) && !ListingText.Has(name, word));
    }

    // A normalized text without the platforms' names ("playstation 2", "n64"), longest first.
    private static string WithoutPlatformWords(string text)
    {
        var stripped = " " + text + " ";
        foreach (var word in Platforms.All.SelectMany(static p => p.Words).OrderByDescending(static w => w.Length))
        {
            stripped = stripped.Replace(" " + word + " ", " ", StringComparison.Ordinal);
        }

        return string.Join(' ', stripped.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
