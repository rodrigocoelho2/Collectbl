using System.Globalization;
using System.Text;

namespace Collectbl.Website.Helpers;

/// <summary>
/// The value and price charts, drawn as SVG paths on the server (the page scripts redraw them when the range changes).
/// The x axis is time, so a gap of days stays a gap; the y axis leaves room above and below the line.
/// </summary>
public static class Charts
{
    /// <summary>The ranges of the value chart: their label and how many days back (0: everything).</summary>
    public static readonly IReadOnlyList<(string Key, string Label, int Days)> Ranges =
    [
        ("1m", "1M", 31),
        ("3m", "3M", 92),
        ("1y", "1Y", 366),
        ("5y", "5Y", 1827),
        ("all", "All", 0),
    ];

    /// <summary>
    /// The points of a range: those since its first day, and the last one before it (so the line starts at the left edge).
    /// </summary>
    /// <param name="points">Every point, oldest first.</param>
    /// <param name="days">How many days back (0: all).</param>
    /// <param name="today">Today.</param>
    /// <returns>The points of the range.</returns>
    public static List<(DateOnly Day, decimal Value)> InRange(IReadOnlyList<(DateOnly Day, decimal Value)> points, int days, DateOnly today)
    {
        if (days <= 0 || points.Count == 0)
        {
            return [.. points];
        }

        var from = today.AddDays(-days);
        var inside = points.Where(p => p.Day >= from).ToList();
        var before = points.LastOrDefault(p => p.Day < from);
        if (before != default)
        {
            inside.Insert(0, (from, before.Value));
        }

        return inside;
    }

    /// <summary>
    /// The line and the area under it.
    /// </summary>
    /// <param name="points">The points, oldest first.</param>
    /// <param name="width">The drawing's width.</param>
    /// <param name="height">The drawing's height.</param>
    /// <returns>The line's path and the area's path (empty when there are no points).</returns>
    public static (string Line, string Area) Paths(IReadOnlyList<(DateOnly Day, decimal Value)> points, int width, int height)
    {
        if (points.Count == 0)
        {
            return (string.Empty, string.Empty);
        }

        var series = points.Count == 1 ? [points[0] with { Day = points[0].Day.AddDays(-1) }, points[0]] : points.ToList();
        var first = series[0].Day.DayNumber;
        var span = Math.Max(1, series[^1].Day.DayNumber - first);
        var min = series.Min(static p => p.Value);
        var max = series.Max(static p => p.Value);
        if (max == min)
        {
            min -= Math.Max(1m, Math.Abs(min) * 0.1m);
            max += Math.Max(1m, Math.Abs(max) * 0.1m);
        }

        var pad = (max - min) * 0.12m;
        min -= pad;
        max += pad;

        var line = new StringBuilder();
        for (var i = 0; i < series.Count; i++)
        {
            var x = (series[i].Day.DayNumber - first) * (decimal)width / span;
            var y = height - ((series[i].Value - min) / (max - min) * height);
            line.Append(i == 0 ? "M" : " L").Append(N(x)).Append(' ').Append(N(y));
        }

        var area = $"{line} L{N(width)} {N(height)} L0 {N(height)} Z";
        return (line.ToString(), area);
    }

    private static string N(decimal value) => Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);
}
