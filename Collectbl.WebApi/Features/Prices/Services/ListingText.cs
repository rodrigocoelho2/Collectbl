using System.Globalization;
using System.Text;
using Collectbl.Library.Platforms;

namespace Collectbl.WebApi.Features.Prices.Services;

/// <summary>
/// Reading listing titles: lower case, no accents, only letters and digits split by single spaces, so "Pokémon
/// Amarillo - GAME BOY (PAL)" becomes "pokemon amarillo game boy pal" and words and phrases can be looked for whole.
/// </summary>
internal static class ListingText
{
    /// <summary>Words that say nothing about which game it is.</summary>
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "the", "of", "a", "an", "and", "to", "in", "on", "for", "version", "edition", "special", "de", "la", "el", "los",
        "las", "del", "y", "e", "der", "die", "das", "und", "le", "les", "du", "des", "et", "il", "di", "vs",
    };

    /// <summary>
    /// The plain form of a text.
    /// </summary>
    /// <param name="text">A title or a name.</param>
    /// <returns>Lower case words without accents, one space apart.</returns>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var decomposed = text.Replace("&", " and ", StringComparison.Ordinal).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (ch is '\'' or '’')
            {
                continue;   // Majora's → majoras
            }

            builder.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Whether a normalized text holds a phrase as whole words ("gb" is in "pokemon gb pal", not in "gba").
    /// </summary>
    /// <param name="text">A normalized text.</param>
    /// <param name="phrase">A normalized phrase.</param>
    /// <returns>True when it is there.</returns>
    public static bool Has(string text, string phrase) =>
        phrase.Length > 0 && (" " + text + " ").Contains(" " + phrase + " ", StringComparison.Ordinal);

    /// <summary>
    /// Whether a normalized text holds any of the phrases.
    /// </summary>
    /// <param name="text">A normalized text.</param>
    /// <param name="phrases">Normalized phrases.</param>
    /// <returns>True when one of them is there.</returns>
    public static bool HasAny(string text, IEnumerable<string> phrases) => phrases.Any(phrase => Has(text, phrase));

    /// <summary>
    /// The words of a name that tell the game apart: no filler, no platform words ("Super Mario 64" keeps 64, it isn't
    /// a platform on its own).
    /// </summary>
    /// <param name="name">The product's name (normalized or not).</param>
    /// <returns>The words, in order, without repeats.</returns>
    public static List<string> Keywords(string? name) =>
        [.. Normalize(name).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(static w => !Filler.Contains(w)).Distinct()];

    /// <summary>
    /// The words to search for a name: the part before a colon ("The Legend of Zelda: A Link to the Past" searches
    /// "legend zelda", and the titles are then checked against every word), at most four words.
    /// </summary>
    /// <param name="name">The product's name.</param>
    /// <returns>The search words.</returns>
    public static string SearchWords(string? name)
    {
        var text = name ?? string.Empty;
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var main = colon > 0 ? text[..colon] : text;
        var words = Keywords(main);
        if (words.Count == 0)
        {
            words = Keywords(text);
        }

        return string.Join(' ', words.Take(4));
    }

    /// <summary>
    /// The platforms a title names, by their words (the longer phrase wins: "game boy color" is the Game Boy Color, not
    /// the Game Boy).
    /// </summary>
    /// <param name="text">A normalized title.</param>
    /// <returns>The keys of the platforms named.</returns>
    public static HashSet<string> PlatformsIn(string text)
    {
        var found = new List<(string Key, string Phrase)>();
        foreach (var platform in Platforms.All)
        {
            foreach (var word in platform.Words)
            {
                if (Has(text, word))
                {
                    found.Add((platform.Key, word));
                }
            }
        }

        // A phrase that sits inside a longer phrase found for another platform doesn't count ("game boy" in "game boy color").
        return [.. found
            .Where(f => !found.Any(o => o.Key != f.Key && o.Phrase.Length > f.Phrase.Length && Has(o.Phrase, f.Phrase)))
            .Select(static f => f.Key)];
    }
}
