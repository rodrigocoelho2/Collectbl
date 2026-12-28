using System.Globalization;
using Collectbl.Library.Enums;
using Collectbl.Library.Items;
using Collectbl.Library.Platforms;
using Collectbl.Sdk.Models;

namespace Collectbl.Website.Helpers;

/// <summary>
/// How numbers, prices, dates and the words of an item are shown (English, euros).
/// </summary>
public static class Fmt
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-IE");

    /// <summary>A price in euros, without the cents from €100 up.</summary>
    /// <param name="amount">The amount.</param>
    /// <returns>"€95", "€9.80", "€3,940" or "—".</returns>
    public static string Euro(decimal? amount)
    {
        if (amount is not { } value)
        {
            return "—";
        }

        var sign = value < 0 ? "−" : string.Empty;
        var abs = Math.Abs(value);
        return sign + "€" + (abs >= 100 || abs == Math.Floor(abs) ? Math.Round(abs, 0, MidpointRounding.AwayFromZero).ToString("#,0", English) : abs.ToString("#,0.00", English));
    }

    /// <summary>A price with its sign, for gains ("+€55", "−€12").</summary>
    /// <param name="amount">The amount.</param>
    /// <returns>The text.</returns>
    public static string SignedEuro(decimal amount) => (amount >= 0 ? "+" : string.Empty) + Euro(amount);

    /// <summary>A percentage with its sign ("+8.6%", "−2%").</summary>
    /// <param name="value">The percentage.</param>
    /// <returns>The text.</returns>
    public static string Percent(decimal value) => (value > 0 ? "+" : value < 0 ? "−" : string.Empty) + Math.Abs(value).ToString("0.#", English) + "%";

    /// <summary>A trend arrow and its percentage ("▲ 12%").</summary>
    /// <param name="trend">The change in %.</param>
    /// <returns>The text, or empty for none.</returns>
    public static string Trend(decimal? trend) => trend switch
    {
        null => string.Empty,
        > 0 => "▲ " + trend.Value.ToString("0.#", English) + "%",
        < 0 => "▼ " + Math.Abs(trend.Value).ToString("0.#", English) + "%",
        _ => "• 0%",
    };

    /// <summary>The class of a trend (up, down or flat).</summary>
    /// <param name="value">The change.</param>
    /// <returns>The class.</returns>
    public static string TrendCss(decimal? value) => value switch
    {
        > 0 => "up",
        < 0 => "down",
        _ => "flat",
    };

    /// <summary>A number for an input (dot decimals, whatever the culture).</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Input(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>A whole number with thousands separators.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Count(decimal value) => value.ToString("#,0", English);

    /// <summary>A date.</summary>
    /// <param name="date">The date.</param>
    /// <returns>"25 February 2022".</returns>
    public static string LongDate(DateOnly date) => date.ToString("d MMMM yyyy", English);

    /// <summary>A short date: the year only when it isn't this one.</summary>
    /// <param name="date">The date.</param>
    /// <returns>"12 Oct" or "12 Oct 2024".</returns>
    public static string ShortDate(DateOnly date) => date.Year == Clock.Today.Year ? date.ToString("d MMM", English) : date.ToString("d MMM yyyy", English);

    /// <summary>A short date of a moment.</summary>
    /// <param name="at">The moment.</param>
    /// <returns>"12 Oct" or "12 Oct 2024".</returns>
    public static string ShortDate(DateTimeOffset at) => ShortDate(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Clock.Zone).DateTime));

    /// <summary>How long ago.</summary>
    /// <param name="at">The time.</param>
    /// <returns>"just now", "5 min ago", "2 h ago", "yesterday", "3 days ago", or the date.</returns>
    public static string Ago(DateTimeOffset at)
    {
        var span = DateTimeOffset.UtcNow - at;
        return span.TotalMinutes < 1 ? "just now"
            : span.TotalMinutes < 60 ? $"{(int)span.TotalMinutes} min ago"
            : span.TotalHours < 24 ? $"{(int)span.TotalHours} h ago"
            : span.TotalDays < 2 ? "yesterday"
            : span.TotalDays < 7 ? $"{(int)span.TotalDays} days ago"
            : ShortDate(at);
    }

    /// <summary>A count with its noun.</summary>
    /// <param name="count">How many.</param>
    /// <param name="one">The noun for one.</param>
    /// <param name="many">The noun for more.</param>
    /// <returns>"1 game", "3 games".</returns>
    public static string Plural(int count, string one, string many) => $"{count.ToString("#,0", English)} {(count == 1 ? one : many)}";

    /// <summary>The initials of a user name (the avatar).</summary>
    /// <param name="userName">The user name.</param>
    /// <returns>One or two letters.</returns>
    public static string Initials(string? userName) =>
        string.IsNullOrEmpty(userName) ? "C" : userName[..1].ToUpperInvariant();

    /// <summary>A colour per user name (the avatar), always the same for the same name.</summary>
    /// <param name="userName">The user name.</param>
    /// <returns>A hex colour that passes 4.5:1 under white text.</returns>
    public static string AvatarColour(string? userName)
    {
        string[] palette = ["#3A3D49", "#5B3E2E", "#3E3A5B", "#2E4E44", "#5B2E3E", "#4A4A2E", "#2E3E5B", "#553A2E"];
        var hash = 0;
        foreach (var c in (userName ?? string.Empty).ToLowerInvariant())
        {
            hash = unchecked((hash * 31) + c);
        }

        return palette[(int)((uint)hash % (uint)palette.Length)];
    }

    /// <summary>What an item is, in a word.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>"Game", "Console"…</returns>
    public static string Kind(ItemKind kind) => kind switch
    {
        ItemKind.Game => "Game",
        ItemKind.Console => "Console",
        ItemKind.Accessory => "Accessory",
        _ => "Other",
    };

    /// <summary>The words on a spine: short enough to read sideways ("Emerald", not "Pokémon Emerald Version").</summary>
    /// <param name="item">The item.</param>
    /// <returns>The words.</returns>
    public static string Spine(ItemDTO item)
    {
        if (item.Kind == ItemKind.Console)
        {
            var console = Platforms.Get(item.PlatformKey).Short;
            return item.Variant is { Length: > 0 } variant && console.Length + variant.Length < 12 ? $"{console} {variant}" : console;
        }

        var name = item.Name;
        foreach (var start in new[] { "Pokémon Legends: ", "Pokémon: ", "Pokémon ", "The Legend of Zelda: ", "Super Mario ", "The " })
        {
            if (name.StartsWith(start, StringComparison.OrdinalIgnoreCase) && name.Length > start.Length + 3)
            {
                name = name[start.Length..];
                break;
            }
        }

        name = name.Split(':')[0].Replace(" Version", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (name.Length <= 15)
        {
            return name;
        }

        var space = name[..14].LastIndexOf(' ');
        return name[..(space > 5 ? space : 13)].TrimEnd() + "…";
    }

    /// <summary>The line under an item's name ("Game Boy · Complete in box").</summary>
    /// <param name="item">The item.</param>
    /// <returns>The words.</returns>
    public static string Sub(ItemDTO item)
    {
        var platform = Platforms.Get(item.PlatformKey);
        var first = item.Kind == ItemKind.Console ? (item.Variant ?? "Console") : platform.Name;
        return $"{first} · {Copies.Label(item.Completeness)}";
    }

    /// <summary>
    /// The gradient behind a cover: the platform's colour, darker at the bottom (a cover with no image, or behind one
    /// while it loads).
    /// </summary>
    /// <param name="platformKey">The platform.</param>
    /// <returns>A CSS background.</returns>
    public static string CoverTint(string platformKey)
    {
        var colour = Platforms.Get(platformKey).Colour;
        return $"linear-gradient(150deg, color-mix(in srgb, {colour} 78%, #fff) 0%, color-mix(in srgb, {colour} 55%, #000) 100%)";
    }

    /// <summary>The value class of where a value comes from.</summary>
    /// <param name="source">The source.</param>
    /// <returns>"From eBay listings", "Your value"…</returns>
    public static string ValueSourceLabel(ValueSource source) => source switch
    {
        ValueSource.Manual => "Your own value",
        ValueSource.Guide => "From eBay listings",
        _ => "No price yet",
    };
}
